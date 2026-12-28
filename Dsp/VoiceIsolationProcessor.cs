namespace SoloVoice.Dsp;

public struct RealtimeTelemetry
{
    public float InputDb;
    public float OutputDb;
    public float SuppressedOtherDb;
    public float SuppressedPeakDb;
    public float SuppressionReductionDb;
    public float TargetPresencePercent;
    public float AgcGainDb;
    public bool IsUserSpeaking;
    public bool IsOtherVoiceSuppressed;
    public bool IsNeuralTseActive;
    public bool IsRnNoiseActive;
    public float EchoReductionDb;
    public float CpuUsagePercent;
    public float LatencyMs;
}

/// <summary>
/// Real-time Voice Isolation Pipeline:
/// - Balanced & Gentle modes: Pure Single-AI VoxLock TSE-BSRNN (natural human voice, ~16 ms neural latency).
/// - Maximum mode: Dual-AI VoxLock TSE-BSRNN + RNNoise (exact v1.0.0 aggressive noise suppression).
/// - Capsule-specific High-Pass + StudioVoiceLeveler for Condenser, Dynamic, Headset, and Laptop/Webcam mics.
/// </summary>
public sealed class VoiceIsolationProcessor : IDisposable
{
    private const int SampleRate = 48000;
    private const int HopSize = 256; // 5.33 ms chunking

    private readonly VoxLockTseEngine _tseEngine = new();
    private readonly RnNoiseAiFilter _rnNoise = new();
    private readonly AcousticEchoCanceller _echoCanceller = new();
    private readonly StudioVoiceLeveler _voiceLeveler = new();
    private readonly VoiceChangerEffect _voiceChanger = new();

    private MicrophoneType _cachedHpMicType = (MicrophoneType)(-1);
    private float _hpB0, _hpB1, _hpB2, _hpA1, _hpA2;
    private float _hpX1, _hpX2, _hpY1, _hpY2;

    private readonly float[] _inHop = new float[HopSize];
    private readonly float[] _rawHop = new float[HopSize];
    private readonly float[] _refHop = new float[HopSize];
    private int _hopFill;
    private float _softSilenceGain = 1.0f;

    // Lock-free async far-end speaker reference ring (used by Voicemeeter SDK callback mode)
    private readonly float[] _asyncRefRing = new float[16384];
    private volatile int _asyncRefWrite;
    private volatile int _asyncRefRead;
    private volatile bool _asyncSelfMonitoring;

    private readonly float[] _delayedInputRmsRing = new float[16];
    private int _rmsRingPos;
    private float _smoothedSuppressedDb = -65f;
    private float _suppressedPeakDb = -65f;
    private int _suppressedPeakHoldHops;

    private readonly float[] _outputRing = new float[SampleRate];
    private int _outRead;
    private int _outWrite;
    private int _outAvail;

    private volatile FilterSettings _settings = new();
    private volatile NeuralVoiceEnrollment _enrollment = new();

    // 12-second Voice Enrollment Recorder
    private readonly object _enrollLock = new();
    private volatile bool _isRecordingEnrollment;
    private float[]? _enrollCaptureBuf;
    private int _enrollWritePos;
    private int _enrollTargetSamples;

    // 10-second A/B Test Recorder
    private volatile bool _isRecordingAbTest;
    private float[]? _abRawBuffer;
    private float[]? _abProcessedBuffer;
    private int _abWritePos;
    private int _abMaxSamples;

    private RealtimeTelemetry _telemetry;
    private long _telemetrySeq;

    public RealtimeTelemetry Telemetry
    {
        get
        {
            var spin = new SpinWait();
            while (true)
            {
                long s1 = Volatile.Read(ref _telemetrySeq);
                if ((s1 & 1L) != 0L)
                {
                    spin.SpinOnce();
                    continue;
                }

                Interlocked.MemoryBarrier();
                RealtimeTelemetry snapshot = _telemetry;
                Interlocked.MemoryBarrier();

                long s2 = Volatile.Read(ref _telemetrySeq);
                if (s1 == s2)
                    return snapshot;

                spin.SpinOnce();
            }
        }
    }
    public VoxLockTseEngine TseEngine => _tseEngine;
    public RnNoiseAiFilter RnNoise => _rnNoise;
    public AcousticEchoCanceller EchoCanceller => _echoCanceller;
    public bool IsRecordingEnrollment => _isRecordingEnrollment;
    public bool IsSpeakerSuppressionEnabled => _settings.SuppressSystemSpeakerAudio;

    public float EnrollmentProgress
    {
        get
        {
            int target = _enrollTargetSamples;
            return target <= 0 ? 0f : Math.Clamp((float)_enrollWritePos / target, 0f, 1f);
        }
    }

    public VoiceIsolationProcessor()
    {
        _telemetry = new RealtimeTelemetry
        {
            InputDb = -65f,
            OutputDb = -65f,
            SuppressedOtherDb = -65f,
            SuppressedPeakDb = -65f,
            LatencyMs = 21f
        };
        UpdateHighPassForMic(MicrophoneType.Condenser);
    }

    private void UpdateHighPassForMic(MicrophoneType micType)
    {
        _cachedHpMicType = micType;
        double cutoffHz = micType switch
        {
            MicrophoneType.Dynamic => 75.0,
            MicrophoneType.Headset => 105.0,
            MicrophoneType.LaptopWebcam => 120.0,
            _ => 85.0
        };
        double fc = cutoffHz / SampleRate;
        double ita = 1.0 / Math.Tan(Math.PI * fc);
        double q = Math.Sqrt(2.0);
        double b0 = ita * ita / (1.0 + q * ita + ita * ita);
        _hpB0 = (float)b0;
        _hpB1 = (float)(-2.0 * b0);
        _hpB2 = (float)b0;
        _hpA1 = (float)(2.0 * (ita * ita - 1.0) / (1.0 + q * ita + ita * ita));
        _hpA2 = (float)(-(1.0 - q * ita + ita * ita) / (1.0 + q * ita + ita * ita));
    }

    public void UpdateSettings(FilterSettings settings) => _settings = settings.Clone();

    public void SetEnrollment(NeuralVoiceEnrollment enrollment)
    {
        var copy = enrollment.Clone();
        _enrollment = copy;
        _tseEngine.ApplyEnrollment(copy);
    }

    public NeuralVoiceEnrollment GetEnrollment() => _enrollment.Clone();

    public void StartVoiceEnrollmentRecording(float durationSeconds = 12f)
    {
        lock (_enrollLock)
        {
            int totalSamples = Math.Max(SampleRate * 4, (int)(durationSeconds * SampleRate));
            _enrollCaptureBuf = new float[totalSamples];
            _enrollWritePos = 0;
            _enrollTargetSamples = totalSamples;
            _isRecordingEnrollment = true;
        }
    }

    public void CancelEnrollmentRecording()
    {
        lock (_enrollLock)
        {
            _isRecordingEnrollment = false;
            _enrollCaptureBuf = null;
        }
    }

    public (bool Success, string Message, NeuralVoiceEnrollment Enrollment) FinishVoiceEnrollment()
    {
        float[]? captured;
        int written;
        lock (_enrollLock)
        {
            _isRecordingEnrollment = false;
            captured = _enrollCaptureBuf;
            written = _enrollWritePos;
            _enrollCaptureBuf = null;
        }

        if (captured == null || written < SampleRate * 3)
        {
            return (false, SoloVoice.Services.Loc.Get("enr_short_err"), _enrollment.Clone());
        }

        var (ok, msg, enrollment) = _tseEngine.CreateEnrollmentFrom48kAudio(captured.AsSpan(0, written));
        if (ok)
        {
            _enrollment = enrollment.Clone();
        }
        return (ok, msg, _enrollment.Clone());
    }

    public void ResetEnrollment()
    {
        lock (_enrollLock)
        {
            _isRecordingEnrollment = false;
            _enrollCaptureBuf = null;
        }
        _enrollment = new NeuralVoiceEnrollment();
        _tseEngine.ApplyEnrollment(null);
    }

    public void StartAbTestRecording(float seconds = 10f)
    {
        int samples = (int)(seconds * SampleRate);
        _abRawBuffer = new float[samples];
        _abProcessedBuffer = new float[samples];
        _abWritePos = 0;
        _abMaxSamples = samples;
        _isRecordingAbTest = true;
    }

    public bool IsRecordingAbTest => _isRecordingAbTest;
    public float AbTestProgress => _abMaxSamples <= 0 ? 0f : Math.Clamp((float)_abWritePos / _abMaxSamples, 0f, 1f);
    public (float[]? Raw, float[]? Processed) GetAbTestBuffers() => (_abRawBuffer, _abProcessedBuffer);

    public void PushSpeakerReferenceSamples(ReadOnlySpan<float> speakerSamples48k, bool selfMonitoringActive)
    {
        _asyncSelfMonitoring = selfMonitoringActive;
        if (selfMonitoringActive || speakerSamples48k.IsEmpty)
        {
            _asyncRefRead = _asyncRefWrite;
            return;
        }

        int mask = _asyncRefRing.Length - 1;
        int w = _asyncRefWrite;
        for (int i = 0; i < speakerSamples48k.Length; i++)
        {
            _asyncRefRing[w & mask] = speakerSamples48k[i];
            w++;
        }
        _asyncRefWrite = w;
    }

    public void Process(ReadOnlySpan<float> input, Span<float> output, float cpuLoadPercent, float baseLatencyMs)
    {
        Span<float> asyncRef = input.Length <= 2048 ? stackalloc float[input.Length] : new float[input.Length];
        bool selfMon = _asyncSelfMonitoring;
        int avail = _asyncRefWrite - _asyncRefRead;
        if (!selfMon && avail > 0)
        {
            int mask = _asyncRefRing.Length - 1;
            if (avail > _asyncRefRing.Length / 2)
            {
                _asyncRefRead = _asyncRefWrite - input.Length;
                avail = input.Length;
            }
            int toRead = Math.Min(avail, input.Length);
            int pad = input.Length - toRead;
            if (pad > 0)
                asyncRef[..pad].Clear();
            int r = _asyncRefRead;
            for (int i = 0; i < toRead; i++)
                asyncRef[pad + i] = _asyncRefRing[(r + i) & mask];
            _asyncRefRead = r + toRead;
        }
        else
        {
            asyncRef.Clear();
        }

        Process(input, asyncRef, output, cpuLoadPercent, baseLatencyMs, selfMon);
    }

    public void Process(
        ReadOnlySpan<float> input,
        ReadOnlySpan<float> speakerReference,
        Span<float> output,
        float cpuLoadPercent,
        float baseLatencyMs,
        bool selfMonitoringActive = false)
    {
        var curMic = _settings.MicType;
        if (curMic != _cachedHpMicType)
            UpdateHighPassForMic(curMic);

        for (int i = 0; i < input.Length; i++)
        {
            float raw = input[i];
            float spkRef = i < speakerReference.Length ? speakerReference[i] : 0f;

            float hp = _hpB0 * raw + _hpB1 * _hpX1 + _hpB2 * _hpX2 + _hpA1 * _hpY1 + _hpA2 * _hpY2;
            _hpX2 = _hpX1; _hpX1 = raw;
            _hpY2 = _hpY1; _hpY1 = hp;

            _rawHop[_hopFill] = raw;
            _inHop[_hopFill] = hp;
            _refHop[_hopFill] = spkRef;
            _hopFill++;

            if (_hopFill == HopSize)
            {
                ProcessHop(cpuLoadPercent, baseLatencyMs, selfMonitoringActive);
                _hopFill = 0;
            }
        }

        int toCopy = Math.Min(output.Length, _outAvail);
        int pad = output.Length - toCopy;
        if (pad > 0)
            output.Slice(0, pad).Clear();

        Span<float> dst = output.Slice(pad, toCopy);
        for (int i = 0; i < toCopy; i++)
        {
            dst[i] = _outputRing[_outRead];
            _outRead++;
            if (_outRead == _outputRing.Length)
                _outRead = 0;
        }
        _outAvail -= toCopy;
    }

    private void ProcessHop(float cpuLoadPercent, float baseLatencyMs, bool selfMonitoringActive)
    {
        var settings = _settings;

        float sumSqIn = 0f;
        for (int i = 0; i < HopSize; i++)
            sumSqIn += _inHop[i] * _inHop[i];
        float rmsIn = MathF.Sqrt(sumSqIn / HopSize);
        float inputDb = 20f * MathF.Log10(rmsIn + 1e-7f);

        bool active = settings.FilterEnabled && !_isRecordingEnrollment;
        bool aecRunning = (active || _isRecordingEnrollment) && settings.SuppressSystemSpeakerAudio;
        bool tseRunning = active && _tseEngine.IsModelLoaded && _tseEngine.IsEnrolled && settings.NeuralVoiceIsolation > 0.01f;
        bool rnRunning = active && settings.AiRnNoiseEnabled && _rnNoise.IsNativeLoaded && settings.AiRnNoiseStrength > 0.01f;

        int delayHops = (rnRunning ? 5 : 3) + 1;
        int readPos = (_rmsRingPos - delayHops) & (_delayedInputRmsRing.Length - 1);
        float alignedInRms = _delayedInputRmsRing[readPos];
        _delayedInputRmsRing[_rmsRingPos] = rmsIn;
        _rmsRingPos = (_rmsRingPos + 1) & (_delayedInputRmsRing.Length - 1);
        float alignedInDb = 20f * MathF.Log10(alignedInRms + 1e-7f);

        Span<float> aecClean = stackalloc float[HopSize];
        Span<float> stage1 = stackalloc float[HopSize];
        Span<float> stage2 = stackalloc float[HopSize];

        // Stage 0: Acoustic Echo Cancellation (cancels PC speakers & system sounds via WASAPI Loopback reference)
        _echoCanceller.ProcessHop(_inHop, _refHop, aecClean, enabled: aecRunning, pauseAdaptation: selfMonitoringActive);
        bool speakerActiveNow = aecRunning && _echoCanceller.IsFarEndActive;
        bool speakerOnlyNow = speakerActiveNow && _echoCanceller.IsFarEndOnlySuppressed;

        if (_isRecordingEnrollment && _enrollCaptureBuf != null)
        {
            for (int i = 0; i < HopSize; i++)
            {
                int pos = _enrollWritePos;
                if (pos >= _enrollCaptureBuf.Length)
                    break;
                _enrollCaptureBuf[pos] = aecClean[i];
                _enrollWritePos = pos + 1;
            }
        }

        // Stage 1: VoxLock TSE-BSRNN Target-Speaker Extraction
        // When speaker suppression is enabled and speakers are actively playing, close the dry-mix bypass in Soft/Balanced modes
        // so speaker bleed never sneaks around the neural mask!
        if (tseRunning)
        {
            float effectiveIsolation = speakerActiveNow
                ? Math.Max(settings.NeuralVoiceIsolation, 0.98f)
                : settings.NeuralVoiceIsolation;
            bool effectiveHardMask = settings.UseHardMaxMask || speakerOnlyNow;
            _tseEngine.Process48k(aecClean, stage1, effectiveIsolation, effectiveHardMask);
        }
        else
        {
            aecClean.CopyTo(stage1);
        }

        // Stage 2: Secondary RNNoise Neural Denoiser (Maximum mode, OR dynamically engaged across Soft/Balanced while speakers play!)
        bool speakerRnAssist = speakerActiveNow && active && _rnNoise.IsNativeLoaded;
        if (rnRunning || speakerRnAssist)
        {
            float rnStrength = rnRunning
                ? (speakerOnlyNow ? Math.Max(settings.AiRnNoiseStrength, 0.94f) : settings.AiRnNoiseStrength)
                : (speakerOnlyNow ? 0.92f : 0.62f);
            _rnNoise.Process(stage1, stage2, rnStrength);
        }
        else
        {
            stage1.CopyTo(stage2);
        }

        float sumSqNeural = 0f;
        for (int i = 0; i < HopSize; i++)
            sumSqNeural += stage2[i] * stage2[i];
        float rmsNeural = MathF.Sqrt(sumSqNeural / HopSize);
        float neuralDb = 20f * MathF.Log10(rmsNeural + 1e-7f);

        float targetSilenceGain = 1.0f;
        if (active && settings.SilenceCleanup > 0.02f && neuralDb < -44.5f)
        {
            float below = Math.Clamp((-44.5f - neuralDb) / 11f, 0f, 1f);
            targetSilenceGain = 1.0f - below * 0.96f * settings.SilenceCleanup;
        }
        if (active && speakerOnlyNow)
        {
            targetSilenceGain = Math.Min(targetSilenceGain, 0.015f);
        }

        float makeupLinear = MathF.Pow(10f, settings.OutputGainDb / 20f);
        for (int i = 0; i < HopSize; i++)
        {
            float rate = targetSilenceGain > _softSilenceGain ? 0.015f : (speakerOnlyNow ? 0.035f : 0.0006f);
            _softSilenceGain += (targetSilenceGain - _softSilenceGain) * rate;
            stage2[i] *= _softSilenceGain * makeupLinear;
        }

        // Stage 3: Studio Broadcast Voice Leveler + Capsule-Specific EQ (never boost AGC during speaker-only playback!)
        bool userSpeakingNow = neuralDb > -45f && !speakerOnlyNow && (!tseRunning || _tseEngine.LastTargetSpeechRatio > 0.25f);
        if (active)
        {
            _voiceLeveler.ProcessHop(stage2, userSpeakingNow, settings.VoiceSmoothingAgc, settings.StudioTonePolish, settings.MicType);
        }

        // Stage 4: Preset Voice Changer
        if (settings.VoiceChangerEnabled && !_isRecordingEnrollment)
        {
            _voiceChanger.ProcessSampleBlock(stage2, settings);
        }

        float sumSqOut = 0f;
        for (int i = 0; i < HopSize; i++)
        {
            float s = stage2[i];
            if (MathF.Abs(s) > 0.65f)
                s = 0.89f * MathF.Tanh(s / 0.89f);

            sumSqOut += s * s;

            if (_outAvail < _outputRing.Length)
            {
                _outputRing[_outWrite] = s;
                _outWrite++;
                if (_outWrite == _outputRing.Length)
                    _outWrite = 0;
                _outAvail++;
            }

            if (_isRecordingAbTest && _abRawBuffer != null && _abProcessedBuffer != null)
            {
                if (_abWritePos < _abMaxSamples)
                {
                    _abRawBuffer[_abWritePos] = _rawHop[i];
                    _abProcessedBuffer[_abWritePos] = s;
                    _abWritePos++;
                }
                else
                {
                    _isRecordingAbTest = false;
                }
            }
        }

        float rmsOut = MathF.Sqrt(sumSqOut / HopSize);
        float outputDb = 20f * MathF.Log10(rmsOut + 1e-7f);

        float rejectedPower = Math.Max(0f, alignedInRms * alignedInRms - rmsNeural * rmsNeural * 1.15f);
        float rejectedRms = MathF.Sqrt(rejectedPower);
        float instantRejectedDb = 20f * MathF.Log10(rejectedRms + 1e-7f);
        float suppressionReductionDb = Math.Max(0f, alignedInDb - neuralDb);

        if (instantRejectedDb > _smoothedSuppressedDb)
            _smoothedSuppressedDb = 0.40f * _smoothedSuppressedDb + 0.60f * instantRejectedDb;
        else
            _smoothedSuppressedDb = 0.92f * _smoothedSuppressedDb + 0.08f * instantRejectedDb;

        float clampedSuppressedDb = Math.Clamp(_smoothedSuppressedDb, -65f, 0f);
        if (clampedSuppressedDb >= _suppressedPeakDb)
        {
            _suppressedPeakDb = clampedSuppressedDb;
            _suppressedPeakHoldHops = 260;
        }
        else if (_suppressedPeakHoldHops > 0)
        {
            _suppressedPeakHoldHops--;
        }
        else
        {
            _suppressedPeakDb = Math.Max(clampedSuppressedDb, _suppressedPeakDb - 0.35f);
        }

        bool otherVoiceSuppressed = active && alignedInDb > -46f && suppressionReductionDb > 8.5f;

        var nextTelemetry = new RealtimeTelemetry
        {
            InputDb = Math.Clamp(inputDb, -70f, 0f),
            OutputDb = Math.Clamp(outputDb, -70f, 0f),
            SuppressedOtherDb = clampedSuppressedDb,
            SuppressedPeakDb = Math.Clamp(_suppressedPeakDb, -65f, 0f),
            SuppressionReductionDb = suppressionReductionDb,
            TargetPresencePercent = Math.Clamp(_tseEngine.LastTargetSpeechRatio * 100f, 0f, 100f),
            AgcGainDb = _voiceLeveler.CurrentAgcGainDb,
            IsUserSpeaking = userSpeakingNow && outputDb > -48f,
            IsOtherVoiceSuppressed = otherVoiceSuppressed,
            IsNeuralTseActive = tseRunning,
            IsRnNoiseActive = rnRunning,
            EchoReductionDb = _echoCanceller.LastEchoReductionDb,
            CpuUsagePercent = cpuLoadPercent,
            LatencyMs = baseLatencyMs + 5.3f + (tseRunning ? 16f : 0f) + (rnRunning ? 10f : 0f)
        };

        long seq = Volatile.Read(ref _telemetrySeq);
        Volatile.Write(ref _telemetrySeq, seq + 1L);
        Interlocked.MemoryBarrier();
        _telemetry = nextTelemetry;
        Interlocked.MemoryBarrier();
        Volatile.Write(ref _telemetrySeq, seq + 2L);
    }

    public void Dispose()
    {
        _tseEngine.Dispose();
        _rnNoise.Dispose();
    }
}
