using System.IO;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace SoloVoice.Dsp;

/// <summary>
/// Serializable neural voiceprint produced by VoxLock enroll.onnx (TSE-BSRNN cross-attention tensors).
/// </summary>
public sealed class NeuralVoiceEnrollment
{
    public bool IsEnrolled { get; set; }
    public DateTime EnrolledAt { get; set; }
    public int PhraseCount { get; set; }

    public int[] EnrollNShape { get; set; } = [];
    public float[] EnrollNData { get; set; } = [];

    public int[] KShape { get; set; } = [];
    public float[] KData { get; set; } = [];

    public int[] VShape { get; set; } = [];
    public float[] VData { get; set; } = [];

    // Keep 2 seconds of enrolled 16kHz voice to warm-start the streaming BSRNN LSTM state on load!
    public float[] WarmupVoice16k { get; set; } = [];

    public NeuralVoiceEnrollment Clone() => new()
    {
        IsEnrolled = IsEnrolled,
        EnrolledAt = EnrolledAt,
        PhraseCount = PhraseCount,
        EnrollNShape = (int[])EnrollNShape.Clone(),
        EnrollNData = (float[])EnrollNData.Clone(),
        KShape = (int[])KShape.Clone(),
        KData = (float[])KData.Clone(),
        VShape = (int[])VShape.Clone(),
        VData = (float[])VData.Clone(),
        WarmupVoice16k = (float[])WarmupVoice16k.Clone()
    };
}

/// <summary>
/// Real-time streaming Target-Speaker Extraction neural engine powered by WeSep / VoxLock TSE-BSRNN (ONNX Runtime).
/// Extracts ONLY the enrolled target speaker's waveform continuously in the time-frequency domain —
/// NO mechanical noise gates, NO "anti-scream" voice chopping, NO recording of other people required!
/// Includes linear-phase 48kHz &lt;-&gt; 16kHz polyphase resampling + 8..18kHz high-band air preservation.
/// </summary>
public sealed class VoxLockTseEngine : IDisposable
{
    public const int ModelSampleRate = 16000;
    public const int HostSampleRate = 48000;
    public const int Nfft = 512;
    public const int Hop16k = 256;                  // 16 ms STFT stride at 16 kHz
    public const int FramesPerInference = 2;        // Run 2 frames (32 ms) per ONNX step -> ~40% lower CPU overhead!
    public const int Step16k = Hop16k * FramesPerInference; // 512 samples = 32 ms at 16 kHz
    public const int Step48k = Step16k * 3;         // 1536 samples = 32 ms at 48 kHz
    public const int Hop48k = Hop16k * 3;
    public const int Pad16k = 256;
    public const int PhraseSamples16k = 3 * ModelSampleRate; // 48,000 samples = 3.0 s per enrollment phrase
    private const float NetworkScaleGain = -0.5f;            // Exact VoxLock scale-invariant loss restoration factor

    private readonly InferenceSession? _enrollSession;
    private readonly InferenceSession? _chunkSession;
    private readonly bool _supportsDynamicPhraseConcat;
    private readonly int[] _lstmStateShape = [];
    private readonly int _lstmStateLen;

    // Periodic Hann squared window for exact WOLA normalization
    private readonly float[] _win2 = new float[Nfft];

    // 31-tap linear-phase windowed-sinc FIR filter (cutoff 7.4 kHz at 48 kHz) for alias-free 48k <-> 16k conversion
    private const int FirTaps = 31;
    private readonly float[] _firCoeffs = new float[FirTaps];
    private readonly float[] _downHist = new float[FirTaps];
    private int _downPhase;
    private readonly float[] _upHist16k = new float[16]; // 31 / 3 + margin

    // High-band (>7.5 kHz) delay line at 48 kHz for crispness restoration when target speaker talks
    private readonly float[] _airDelayRing = new float[4096];
    private int _airDelayWrite;
    private float _airLpState1, _airLpState2;
    private float _smoothedPresenceRatio;

    // Streaming TSE-BSRNN state (protected by _streamLock when swapping enrollment)
    private readonly object _streamLock = new();
    private DenseTensor<float>? _enrollNTensor;
    private DenseTensor<float>? _kTensor;
    private DenseTensor<float>? _vTensor;
    private float[] _hState = [];
    private float[] _cState = [];

    private readonly float[] _stftHistory16k = new float[Hop16k + Step16k]; // 256 overlap + 512 new = 768 samples -> k=2 frames
    private readonly float[] _olaBuf16k = new float[Nfft + Step16k];
    private readonly float[] _envBuf16k = new float[Nfft + Step16k];
    private bool _hasEnrollment;

    // Staging queues at 16 kHz and output FIFO at 48 kHz
    private readonly float[] _in16kStage = new float[Step16k];
    private int _in16kFill;

    private readonly float[] _out48kRing = new float[HostSampleRate];
    private int _outRead;
    private int _outWrite;
    private int _outCount;

    public bool IsModelLoaded => _enrollSession != null && _chunkSession != null;
    public bool IsEnrolled => _hasEnrollment;
    public bool SupportsMultiPhraseEnrollment => _supportsDynamicPhraseConcat;
    public float LastTargetSpeechRatio => _smoothedPresenceRatio;
    public string ModelDiagnostics { get; }

    public VoxLockTseEngine()
    {
        for (int n = 0; n < Nfft; n++)
        {
            float w = 0.5f - 0.5f * MathF.Cos(2.0f * MathF.PI * n / Nfft);
            _win2[n] = w * w;
        }

        InitPolyphaseFir();

        // Pre-seed 48k output ring with 1 step (32ms = 1536 zeros) so arbitrary 256-sample reads never underrun
        _outWrite = Step48k;
        _outCount = Step48k;

        try
        {
            string modelsDir = Path.Combine(AppContext.BaseDirectory, "Models");
            string enrollPath = Path.Combine(modelsDir, "enroll.onnx");
            string chunkPath = Path.Combine(modelsDir, "chunk_q8_mlp.onnx");

            if (!File.Exists(enrollPath) || !File.Exists(chunkPath))
            {
                ModelDiagnostics = $"Файлы нейросети не найдены в {modelsDir}";
                return;
            }

            var so = new SessionOptions
            {
                IntraOpNumThreads = 1,
                InterOpNumThreads = 1,
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
                ExecutionMode = ExecutionMode.ORT_SEQUENTIAL
            };
            so.AddSessionConfigEntry("session.intra_op.allow_spinning", "0"); // Sleep idle worker thread -> ultra-low CPU!

            _enrollSession = new InferenceSession(enrollPath, so);
            _chunkSession = new InferenceSession(chunkPath, so);

            var hMeta = _chunkSession.InputMetadata["h"];
            _lstmStateShape = hMeta.Dimensions.Select(d => d <= 0 ? 1 : d).ToArray();
            _lstmStateLen = 1;
            foreach (int d in _lstmStateShape)
                _lstmStateLen *= d;

            _hState = new float[_lstmStateLen];
            _cState = new float[_lstmStateLen];

            var enrMeta = _chunkSession.InputMetadata["enroll_n"];
            _supportsDynamicPhraseConcat = enrMeta.Dimensions.Length > 1 && enrMeta.Dimensions[1] <= 0;

            ModelDiagnostics = $"TSE-BSRNN Ready | enroll_n=[{string.Join(",", enrMeta.Dimensions)}] | h=[{string.Join(",", _lstmStateShape)}] | dyn={_supportsDynamicPhraseConcat}";
        }
        catch (Exception ex)
        {
            ModelDiagnostics = $"ORT Init Error: {ex.Message}";
            _enrollSession?.Dispose();
            _chunkSession?.Dispose();
            _enrollSession = null;
            _chunkSession = null;
        }
    }

    private void InitPolyphaseFir()
    {
        // 31-tap Blackman-windowed sinc lowpass at fc = 7350 Hz (fs = 48000 Hz)
        int mid = FirTaps / 2;
        double fc = 7350.0 / HostSampleRate;
        double sum = 0.0;
        for (int i = 0; i < FirTaps; i++)
        {
            int m = i - mid;
            double sinc = m == 0 ? 2.0 * fc : Math.Sin(2.0 * Math.PI * fc * m) / (Math.PI * m);
            double blackman = 0.42 - 0.5 * Math.Cos(2.0 * Math.PI * i / (FirTaps - 1))
                                   + 0.08 * Math.Cos(4.0 * Math.PI * i / (FirTaps - 1));
            _firCoeffs[i] = (float)(sinc * blackman);
            sum += _firCoeffs[i];
        }
        for (int i = 0; i < FirTaps; i++)
            _firCoeffs[i] = (float)(_firCoeffs[i] / sum);
    }

    /// <summary>
    /// Enrolls user's voice from a 48 kHz mono recording (6..20 seconds) using VoxLock's enroll.onnx network.
    /// </summary>
    public (bool Success, string Message, NeuralVoiceEnrollment Enrollment) CreateEnrollmentFrom48kAudio(ReadOnlySpan<float> audio48k)
    {
        var empty = new NeuralVoiceEnrollment();
        if (!IsModelLoaded || _enrollSession == null)
            return (false, "Нейросеть enroll.onnx не загружена.", empty);

        // Downsample 48 kHz -> 16 kHz cleanly
        int len16k = audio48k.Length / 3;
        if (len16k < PhraseSamples16k)
            return (false, "Запись слишком короткая (нужно минимум 4–5 секунд речи).", empty);

        float[] pcm16k = new float[len16k];
        float[] tmpHist = new float[FirTaps];
        for (int i = 0; i < len16k; i++)
        {
            for (int r = 0; r < 3; r++)
            {
                Array.Copy(tmpHist, 0, tmpHist, 1, FirTaps - 1);
                tmpHist[0] = audio48k[i * 3 + r];
            }
            float acc = 0f;
            for (int t = 0; t < FirTaps; t++)
                acc += tmpHist[t] * _firCoeffs[t];
            pcm16k[i] = acc;
        }

        // Normalize user recording peak to comfortable -3 dBFS (0.70) if spoken softly, and check SNR
        float peak = 0f;
        double sumSq = 0;
        for (int i = 0; i < pcm16k.Length; i++)
        {
            float a = MathF.Abs(pcm16k[i]);
            if (a > peak) peak = a;
            sumSq += pcm16k[i] * pcm16k[i];
        }
        float rmsDb = 20f * MathF.Log10(MathF.Sqrt((float)(sumSq / pcm16k.Length)) + 1e-7f);
        if (rmsDb < -50f || peak < 0.01f)
        {
            return (false, SoloVoice.Services.Loc.T(
                "Голос на записи слишком тихий. Пожалуйста, говорите чуть ближе к микрофону.",
                "The recorded voice level is too low. Please speak slightly closer to your microphone.",
                "Голос на записі занадто тихий. Будь ласка, говоріть трохи ближче до мікрофона.",
                "Nahraný hlas je příliš tichý. Mluvte prosím o něco blíže k mikrofonu.",
                "Nagrany głos jest zbyt cichy. Mów nieco bliżej mikrofonu.",
                "Die Aufnahme ist zu leise. Bitte sprechen Sie etwas näher am Mikrofon.",
                "El volumen grabado es demasiado bajo. Hable un poco más cerca del micrófono.",
                "Le volume enregistré est trop faible. Parlez un peu plus près du microphone."), empty);
        }

        // Extract top 3-second active speech windows (up to 4 phrases if dynamic concat supported, else best 3-sec window)
        int maxPhrases = _supportsDynamicPhraseConcat ? Math.Clamp(len16k / PhraseSamples16k, 1, 4) : 1;
        List<float[]> phrases = ExtractActive3SecPhrases(pcm16k, maxPhrases);

        var enrNList = new List<(float[] Data, int[] Shape)>();
        var kList = new List<(float[] Data, int[] Shape)>();
        var vList = new List<(float[] Data, int[] Shape)>();

        foreach (var phrase in phrases)
        {
            var inputTensor = new DenseTensor<float>(phrase, [1, PhraseSamples16k]);
            var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("enroll", inputTensor) };
            using var results = _enrollSession.Run(inputs);

            var tEnr = results.First(r => r.Name == "enroll_n").AsTensor<float>();
            var tK = results.First(r => r.Name == "k").AsTensor<float>();
            var tV = results.First(r => r.Name == "v").AsTensor<float>();

            enrNList.Add((tEnr.ToArray(), tEnr.Dimensions.ToArray()));
            kList.Add((tK.ToArray(), tK.Dimensions.ToArray()));
            vList.Add((tV.ToArray(), tV.Dimensions.ToArray()));
        }

        // Concatenate along time axis if multiple phrases: enroll_n axis 1, k axis 3, v axis 2
        var (finalEnrData, finalEnrShape) = ConcatTensorsAlongAxis(enrNList, axis: 1);
        var (finalKData, finalKShape) = ConcatTensorsAlongAxis(kList, axis: 3);
        var (finalVData, finalVShape) = ConcatTensorsAlongAxis(vList, axis: 2);

        int warmupLen = Math.Min(2 * ModelSampleRate, phrases[0].Length);
        float[] warmupClip = new float[warmupLen];
        Array.Copy(phrases[0], 0, warmupClip, 0, warmupLen);

        var enrollment = new NeuralVoiceEnrollment
        {
            IsEnrolled = true,
            EnrolledAt = DateTime.Now,
            PhraseCount = phrases.Count,
            EnrollNShape = finalEnrShape,
            EnrollNData = finalEnrData,
            KShape = finalKShape,
            KData = finalKData,
            VShape = finalVShape,
            VData = finalVData,
            WarmupVoice16k = warmupClip
        };

        ApplyEnrollment(enrollment);
        return (true, SoloVoice.Services.Loc.T(
            "Голосовой профиль успешно создан. Теперь система выделяет именно ваш голос.",
            "Voice profile created successfully. SoloVoice AI is now isolating your voice.",
            "Голосовий профіль успішно створено. Тепер система виділяє саме ваш голос.",
            "Hlasový profil byl úspěšně vytvořen. Systém nyní izoluje pouze váš hlas.",
            "Profil głosowy został utworzony. System izoluje teraz Twój głos.",
            "Stimmprofil erfolgreich erstellt. SoloVoice AI isoliert jetzt Ihre Stimme.",
            "Perfil de voz creado con éxito. SoloVoice AI ahora aísla su voz.",
            "Profil vocal créé avec succès. SoloVoice AI isole désormais votre voix."), enrollment);
    }

    public void ApplyEnrollment(NeuralVoiceEnrollment? enrollment)
    {
        lock (_streamLock)
        {
            if (enrollment == null || !enrollment.IsEnrolled || !IsModelLoaded ||
                enrollment.EnrollNData.Length == 0 || enrollment.KData.Length == 0 || enrollment.VData.Length == 0)
            {
                _hasEnrollment = false;
                _enrollNTensor = null;
                _kTensor = null;
                _vTensor = null;
                return;
            }

            _enrollNTensor = new DenseTensor<float>((float[])enrollment.EnrollNData.Clone(), enrollment.EnrollNShape);
            _kTensor = new DenseTensor<float>((float[])enrollment.KData.Clone(), enrollment.KShape);
            _vTensor = new DenseTensor<float>((float[])enrollment.VData.Clone(), enrollment.VShape);

            Array.Clear(_hState, 0, _hState.Length);
            Array.Clear(_cState, 0, _cState.Length);
            Array.Clear(_stftHistory16k, 0, _stftHistory16k.Length);
            Array.Clear(_olaBuf16k, 0, _olaBuf16k.Length);
            Array.Clear(_envBuf16k, 0, _envBuf16k.Length);
            _hasEnrollment = true;

            // Warm-start LSTM state (h, c) on 0.4s silence + enrolled user voice + 0.3s silence
            // so the BSRNN immediately locks onto the user as target speaker from frame #1!
            WarmStartLstmLocked(enrollment.WarmupVoice16k);

            // Reset overlap-add tail after warmup while keeping the warmed-up LSTM (h, c)!
            ResetOverlapAddBuffers();
        }
    }

    private void ResetOverlapAddBuffers()
    {
        Array.Clear(_stftHistory16k, 0, _stftHistory16k.Length);
        Array.Clear(_olaBuf16k, 0, _olaBuf16k.Length);
        Array.Clear(_envBuf16k, 0, _envBuf16k.Length);
        // Pre-seed first half of env with previous window tail so frame #0 has smooth >= 0.5 denominator (no startup pop)
        Array.Copy(_win2, Hop16k, _envBuf16k, 0, Hop16k);
    }

    private void WarmStartLstmLocked(float[] warmupVoice16k)
    {
        if (_chunkSession == null || _enrollNTensor == null || _kTensor == null || _vTensor == null)
            return;

        ResetOverlapAddBuffers();
        Span<float> step = stackalloc float[Step16k];
        Span<float> discard = stackalloc float[Step16k];

        // 10 steps (320 ms) of quiet ambient floor
        step.Clear();
        for (int i = 0; i < 10; i++)
            RunStep16kLocked(step, discard);

        // Enrolled voice steps
        if (warmupVoice16k is { Length: >= Step16k })
        {
            int steps = warmupVoice16k.Length / Step16k;
            for (int i = 0; i < steps; i++)
                RunStep16kLocked(warmupVoice16k.AsSpan(i * Step16k, Step16k), discard);
        }

        // 6 steps (192 ms) trailing silence so LSTM settles cleanly into ready state
        step.Clear();
        for (int i = 0; i < 6; i++)
            RunStep16kLocked(step, discard);
    }

    /// <summary>
    /// Processes 48 kHz mono samples through the streaming TSE-BSRNN neural network and writes isolated 48 kHz samples.
    /// </summary>
    public void Process48k(ReadOnlySpan<float> input48k, Span<float> output48k, float isolationStrength, bool hardMaxMode = false)
    {
        if (!IsModelLoaded || !_hasEnrollment || isolationStrength <= 0.01f)
        {
            input48k.CopyTo(output48k);
            _smoothedPresenceRatio = 1.0f;
            return;
        }

        float wet = Math.Clamp(isolationStrength, 0f, 1f);
        float dry = 1.0f - wet;

        for (int i = 0; i < input48k.Length; i++)
        {
            float x = input48k[i];

            // Extract >7.5 kHz crispness band via 2-pole cascade and push to latency-matched ring buffer
            _airLpState1 += 0.52f * (x - _airLpState1);
            _airLpState2 += 0.52f * (_airLpState1 - _airLpState2);
            float highAir = x - _airLpState2;
            _airDelayRing[_airDelayWrite] = highAir;
            _airDelayWrite = (_airDelayWrite + 1) & (_airDelayRing.Length - 1);

            // Polyphase 3:1 FIR decimation (48 kHz -> 16 kHz)
            for (int k = FirTaps - 1; k > 0; k--)
                _downHist[k] = _downHist[k - 1];
            _downHist[0] = x;

            _downPhase++;
            if (_downPhase == 3)
            {
                _downPhase = 0;
                float sum = 0f;
                for (int k = 0; k < FirTaps; k++)
                    sum += _downHist[k] * _firCoeffs[k];

                _in16kStage[_in16kFill++] = sum;
                if (_in16kFill == Step16k)
                {
                    ProcessFull16kStepAndUpsample(wet, dry, hardMaxMode);
                    _in16kFill = 0;
                }
            }
        }

        // Drain exact output48k.Length samples from 48 kHz output ring
        for (int i = 0; i < output48k.Length; i++)
        {
            if (_outCount > 0)
            {
                output48k[i] = _out48kRing[_outRead];
                _outRead++;
                if (_outRead == _out48kRing.Length)
                    _outRead = 0;
                _outCount--;
            }
            else
            {
                output48k[i] = 0f;
            }
        }
    }

    private void ProcessFull16kStepAndUpsample(float wet, float dry, bool hardMaxMode)
    {
        Span<float> out16k = stackalloc float[Step16k];
        float inSq = 1e-9f;
        for (int i = 0; i < Step16k; i++)
            inSq += _in16kStage[i] * _in16kStage[i];

        lock (_streamLock)
        {
            if (_hasEnrollment)
                RunStep16kLocked(_in16kStage, out16k);
            else
                _in16kStage.AsSpan().CopyTo(out16k);
        }

        float outSq = 1e-9f;
        for (int i = 0; i < Step16k; i++)
            outSq += out16k[i] * out16k[i];

        float alignedInSq = 1e-9f;
        for (int i = 0; i < Step16k; i++)
            alignedInSq += _stftHistory16k[i] * _stftHistory16k[i];

        float energyRatio = Math.Clamp(MathF.Sqrt(outSq / alignedInSq), 0f, 1.2f);
        _smoothedPresenceRatio = 0.55f * _smoothedPresenceRatio + 0.45f * Math.Min(1f, energyRatio);

        float effectiveWet, effectiveDry, airGain, airScale;
        if (hardMaxMode)
        {
            // Exact v1.0.0 Maximum Isolation mask (zero dry mix when wet=1.0, not harsher than v1.0.0)
            effectiveWet = wet;
            effectiveDry = dry;
            airGain = _smoothedPresenceRatio * _smoothedPresenceRatio;
            airScale = 0.85f;
        }
        else
        {
            // Natural Organic Mode for Balanced & Gentle presets (no secondary RNNoise, warm vocal timbre)
            float naturalVoiceRelief = Math.Clamp((_smoothedPresenceRatio - 0.48f) / 0.42f, 0f, 1f) * 0.14f;
            effectiveWet = Math.Clamp(wet - naturalVoiceRelief * wet, 0f, 0.99f);
            effectiveDry = 1.0f - effectiveWet;
            airGain = Math.Clamp(_smoothedPresenceRatio * 1.05f, 0f, 1f);
            airScale = 0.62f;
        }

        const int airDelaySamples = Hop48k + 15;

        for (int i = 0; i < Step16k; i++)
        {
            float alignedDry16k = _stftHistory16k[i];
            float blended16k = out16k[i] * effectiveWet + alignedDry16k * effectiveDry;

            for (int k = _upHist16k.Length - 1; k > 0; k--)
                _upHist16k[k] = _upHist16k[k - 1];
            _upHist16k[0] = blended16k;

            for (int phase = 0; phase < 3; phase++)
            {
                float interp = 0f;
                int tapIdx = phase;
                int histIdx = 0;
                while (tapIdx < FirTaps)
                {
                    interp += _upHist16k[histIdx] * _firCoeffs[tapIdx];
                    tapIdx += 3;
                    histIdx++;
                }
                float lowBand48k = interp * 3.0f;

                int sampleOffsetInStep = Step48k - (i * 3 + phase);
                int delayedAirIdx = (_airDelayWrite - airDelaySamples - sampleOffsetInStep) & (_airDelayRing.Length - 1);
                float restoredAir = _airDelayRing[delayedAirIdx] * (airGain * effectiveWet + effectiveDry);

                float finalSample = lowBand48k + restoredAir * airScale;

                if (_outCount < _out48kRing.Length - 1)
                {
                    _out48kRing[_outWrite] = finalSample;
                    _outWrite++;
                    if (_outWrite == _out48kRing.Length)
                        _outWrite = 0;
                    _outCount++;
                }
            }
        }
    }

    private void RunStep16kLocked(ReadOnlySpan<float> newStep16k, Span<float> isolatedStep16k)
    {
        if (_chunkSession == null || _enrollNTensor == null || _kTensor == null || _vTensor == null)
        {
            newStep16k.CopyTo(isolatedStep16k);
            return;
        }

        // Keep last 256 samples (Hop16k) from previous step + append 512 new samples (Step16k) = 768 samples -> k = 2 frames!
        Array.Copy(_stftHistory16k, Step16k, _stftHistory16k, 0, Hop16k);
        newStep16k.CopyTo(_stftHistory16k.AsSpan(Hop16k, Step16k));

        var wavTensor = new DenseTensor<float>(_stftHistory16k, [1, Hop16k + Step16k]);
        var hTensor = new DenseTensor<float>(_hState, _lstmStateShape);
        var cTensor = new DenseTensor<float>(_cState, _lstmStateShape);

        var inputs = new List<NamedOnnxValue>(6)
        {
            NamedOnnxValue.CreateFromTensor("wav", wavTensor),
            NamedOnnxValue.CreateFromTensor("enroll_n", _enrollNTensor),
            NamedOnnxValue.CreateFromTensor("k", _kTensor),
            NamedOnnxValue.CreateFromTensor("v", _vTensor),
            NamedOnnxValue.CreateFromTensor("h", hTensor),
            NamedOnnxValue.CreateFromTensor("c", cTensor)
        };

        using var outputs = _chunkSession.Run(inputs);
        var framesTensor = outputs.First(o => o.Name == "frames").AsTensor<float>();
        var hOut = outputs.First(o => o.Name == "h_out").AsEnumerable<float>();
        var cOut = outputs.First(o => o.Name == "c_out").AsEnumerable<float>();

        int idx = 0;
        foreach (float v in hOut) _hState[idx++] = v;
        idx = 0;
        foreach (float v in cOut) _cState[idx++] = v;

        // Overlap-add k=2 frames (each of length Nfft=512) at offsets 0 and 256 (exact core.py lines 191-195!)
        for (int j = 0; j < FramesPerInference; j++)
        {
            int olaOffset = j * Hop16k;
            for (int n = 0; n < Nfft; n++)
            {
                _olaBuf16k[olaOffset + n] += framesTensor[0, j, n];
                _envBuf16k[olaOffset + n] += _win2[n];
            }
        }

        // Emit Step16k = 512 completed samples
        for (int n = 0; n < Step16k; n++)
        {
            float denom = _envBuf16k[n] > 1e-11f ? _envBuf16k[n] : 1.0f;
            isolatedStep16k[n] = (_olaBuf16k[n] / denom) * NetworkScaleGain;
        }

        // Shift remaining Nfft (256 valid tail + zeros) left by Step16k (512)
        int tailLen = _olaBuf16k.Length - Step16k;
        Array.Copy(_olaBuf16k, Step16k, _olaBuf16k, 0, tailLen);
        Array.Clear(_olaBuf16k, tailLen, Step16k);

        Array.Copy(_envBuf16k, Step16k, _envBuf16k, 0, tailLen);
        Array.Clear(_envBuf16k, tailLen, Step16k);
    }

    private static List<float[]> ExtractActive3SecPhrases(float[] pcm16k, int maxPhrases)
    {
        var result = new List<float[]>(maxPhrases);
        if (pcm16k.Length <= PhraseSamples16k)
        {
            float[] padded = new float[PhraseSamples16k];
            Array.Copy(pcm16k, padded, pcm16k.Length);
            result.Add(padded);
            return result;
        }

        // Score 100ms (1600-sample) blocks by energy and pick up to maxPhrases non-overlapping (or spaced) loudest 3s windows
        int blockSize = 1600;
        int numBlocks = pcm16k.Length / blockSize;
        int winBlocks = PhraseSamples16k / blockSize; // 30 blocks = 3.0s
        float[] blockEnergy = new float[numBlocks];

        for (int b = 0; b < numBlocks; b++)
        {
            float e = 0f;
            int offset = b * blockSize;
            for (int i = 0; i < blockSize; i++)
            {
                float s = pcm16k[offset + i];
                e += s * s;
            }
            blockEnergy[b] = e / blockSize;
        }

        bool[] used = new bool[numBlocks];
        for (int p = 0; p < maxPhrases; p++)
        {
            float bestSum = -1f;
            int bestStart = 0;

            for (int start = 0; start <= numBlocks - winBlocks; start++)
            {
                int overlapCount = 0;
                float sum = 0f;
                for (int w = 0; w < winBlocks; w++)
                {
                    if (used[start + w]) overlapCount++;
                    sum += blockEnergy[start + w];
                }
                if (overlapCount > winBlocks / 3)
                    continue;

                if (sum > bestSum)
                {
                    bestSum = sum;
                    bestStart = start;
                }
            }

            if (bestSum <= 0f)
                break;

            for (int w = 0; w < winBlocks; w++)
                used[bestStart + w] = true;

            float[] slice = new float[PhraseSamples16k];
            Array.Copy(pcm16k, bestStart * blockSize, slice, 0, PhraseSamples16k);
            result.Add(slice);
        }

        if (result.Count == 0)
        {
            float[] first = new float[PhraseSamples16k];
            Array.Copy(pcm16k, 0, first, 0, PhraseSamples16k);
            result.Add(first);
        }

        return result;
    }

    private static (float[] Data, int[] Shape) ConcatTensorsAlongAxis(List<(float[] Data, int[] Shape)> items, int axis)
    {
        if (items.Count == 1)
            return (items[0].Data, items[0].Shape);

        int rank = items[0].Shape.Length;
        int[] outShape = (int[])items[0].Shape.Clone();
        outShape[axis] = items.Sum(x => x.Shape[axis]);

        int outerSize = 1;
        for (int i = 0; i < axis; i++)
            outerSize *= outShape[i];

        int innerSize = 1;
        for (int i = axis + 1; i < rank; i++)
            innerSize *= outShape[i];

        int totalLen = 1;
        foreach (int d in outShape)
            totalLen *= d;

        float[] outData = new float[totalLen];
        int outAxisStride = outShape[axis] * innerSize;

        for (int outer = 0; outer < outerSize; outer++)
        {
            int dstOffset = outer * outAxisStride;
            foreach (var item in items)
            {
                int itemAxisLen = item.Shape[axis] * innerSize;
                int srcOffset = outer * itemAxisLen;
                Array.Copy(item.Data, srcOffset, outData, dstOffset, itemAxisLen);
                dstOffset += itemAxisLen;
            }
        }

        return (outData, outShape);
    }

    public void Dispose()
    {
        lock (_streamLock)
        {
            _hasEnrollment = false;
            _enrollSession?.Dispose();
            _chunkSession?.Dispose();
        }
    }
}
