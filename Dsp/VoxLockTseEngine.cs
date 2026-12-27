using System.IO;
using System.Numerics;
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
/// Optimized for ultra-low RAM &amp; CPU footprint:
///   - Lazy on-demand loading/unloading of enroll.onnx (keeps only chunk_q8_mlp.onnx in RAM during normal operation).
///   - Compact ONNX arena allocation strategy (kSameAsRequested) preventing multi-hundred-MB slab over-reservation.
///   - Zero-allocation, zero-copy pinned OrtValue ping-pong streaming (0 heap allocations &amp; 0 state copies per step).
///   - Ring-buffered symmetric linear-phase 48kHz &lt;-&gt; 16kHz polyphase resampling.
/// </summary>
public sealed class VoxLockTseEngine : IDisposable
{
    public const int ModelSampleRate = 16000;
    public const int HostSampleRate = 48000;
    public const int Nfft = 512;
    public const int Hop16k = 256;                          // 16 ms STFT stride at 16 kHz
    public const int FramesPerInference = 2;                // Run 2 frames (32 ms) per ONNX step
    public const int Step16k = Hop16k * FramesPerInference; // 512 samples = 32 ms at 16 kHz
    public const int Step48k = Step16k * 3;                 // 1536 samples = 32 ms at 48 kHz
    public const int Hop48k = Hop16k * 3;
    public const int Pad16k = 256;
    public const int PhraseSamples16k = 3 * ModelSampleRate; // 48,000 samples = 3.0 s per enrollment phrase
    private const float NetworkScaleGain = -0.5f;            // Exact VoxLock scale-invariant loss restoration factor

    private static readonly string[] ChunkInputNames = ["wav", "enroll_n", "k", "v", "h", "c"];
    private static readonly string[] ChunkOutputNames = ["frames", "h_out", "c_out"];

    private readonly string _enrollModelPath = "";
    private readonly InferenceSession? _chunkSession;
    private readonly RunOptions? _runOptions;
    private readonly bool _supportsDynamicPhraseConcat;
    private readonly long[] _lstmStateShape64 = [];
    private readonly int _lstmStateLen;

    // Periodic Hann squared window for exact WOLA normalization
    private readonly float[] _win2 = new float[Nfft];

    // 31-tap symmetric linear-phase windowed-sinc FIR filter (cutoff 7.35 kHz at 48 kHz)
    // Using double-mirrored 64-slot / 32-slot ring buffers eliminates 1,680,000 array-shift writes per second!
    private const int FirTaps = 31;
    private readonly float[] _firCoeffs = new float[FirTaps];
    private readonly float[] _downRing = new float[64]; // double-written [0..31] and [32..63] for contiguous 31-tap reads
    private int _downRingHead = 31;
    private int _downPhase;
    private readonly float[] _upRing16k = new float[32]; // double-written [0..15] and [16..31] for contiguous 11-tap reads
    private int _upRingHead = 15;

    // High-band (>7.5 kHz) delay line at 48 kHz for crispness restoration when target speaker talks
    private readonly float[] _airDelayRing = new float[4096];
    private int _airDelayWrite;
    private float _airLpState1, _airLpState2;
    private float _smoothedPresenceRatio;

    // Zero-copy pinned buffers & OrtValues for streaming TSE-BSRNN (protected by _streamLock)
    private readonly object _streamLock = new();
    private readonly float[] _stftHistory16k;
    private readonly float[] _framesOutBuf;
    private readonly float[] _hBufA;
    private readonly float[] _hBufB;
    private readonly float[] _cBufA;
    private readonly float[] _cBufB;

    private OrtValue? _wavOrt;
    private OrtValue? _framesOutOrt;
    private OrtValue? _hOrtA;
    private OrtValue? _hOrtB;
    private OrtValue? _cOrtA;
    private OrtValue? _cOrtB;
    private OrtValue? _enrollNOrt;
    private OrtValue? _kOrt;
    private OrtValue? _vOrt;
    private float[]? _pinnedEnrN;
    private float[]? _pinnedK;
    private float[]? _pinnedV;

    private OrtValue[]? _inputsAB;  // reads h=A, c=A
    private OrtValue[]? _outputsAB; // writes h_out=B, c_out=B
    private OrtValue[]? _inputsBA;  // reads h=B, c=B
    private OrtValue[]? _outputsBA; // writes h_out=A, c_out=A
    private bool _pingPongUseA = true;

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

    public bool IsModelLoaded => _chunkSession != null && !string.IsNullOrEmpty(_enrollModelPath);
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

        _stftHistory16k = GC.AllocateArray<float>(Hop16k + Step16k, pinned: true);
        _framesOutBuf = GC.AllocateArray<float>(FramesPerInference * Nfft, pinned: true);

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
                _hBufA = [];
                _hBufB = [];
                _cBufA = [];
                _cBufB = [];
                ModelDiagnostics = SoloVoice.Services.Loc.Fmt("err_models_missing", modelsDir);
                return;
            }

            _enrollModelPath = enrollPath;

            // Load ONLY the lightweight streaming chunk_q8_mlp.onnx at startup!
            // enroll.onnx is loaded lazily on-demand ONLY when recording a 12-second voice profile and immediately unloaded.
            using var so = CreateCompactSessionOptions();
            _chunkSession = new InferenceSession(chunkPath, so);
            _runOptions = new RunOptions();

            var hMeta = _chunkSession.InputMetadata["h"];
            int[] hDims32 = hMeta.Dimensions.Select(d => d <= 0 ? 1 : d).ToArray();
            _lstmStateShape64 = hDims32.Select(d => (long)d).ToArray();
            _lstmStateLen = 1;
            foreach (int d in hDims32)
                _lstmStateLen *= d;

            _hBufA = GC.AllocateArray<float>(_lstmStateLen, pinned: true);
            _hBufB = GC.AllocateArray<float>(_lstmStateLen, pinned: true);
            _cBufA = GC.AllocateArray<float>(_lstmStateLen, pinned: true);
            _cBufB = GC.AllocateArray<float>(_lstmStateLen, pinned: true);

            _wavOrt = OrtValue.CreateTensorValueFromMemory(
                OrtMemoryInfo.DefaultInstance,
                _stftHistory16k.AsMemory(),
                [1L, Hop16k + Step16k]);

            _framesOutOrt = OrtValue.CreateTensorValueFromMemory(
                OrtMemoryInfo.DefaultInstance,
                _framesOutBuf.AsMemory(),
                [1L, FramesPerInference, Nfft]);

            _hOrtA = OrtValue.CreateTensorValueFromMemory(OrtMemoryInfo.DefaultInstance, _hBufA.AsMemory(), _lstmStateShape64);
            _hOrtB = OrtValue.CreateTensorValueFromMemory(OrtMemoryInfo.DefaultInstance, _hBufB.AsMemory(), _lstmStateShape64);
            _cOrtA = OrtValue.CreateTensorValueFromMemory(OrtMemoryInfo.DefaultInstance, _cBufA.AsMemory(), _lstmStateShape64);
            _cOrtB = OrtValue.CreateTensorValueFromMemory(OrtMemoryInfo.DefaultInstance, _cBufB.AsMemory(), _lstmStateShape64);

            var enrMeta = _chunkSession.InputMetadata["enroll_n"];
            _supportsDynamicPhraseConcat = enrMeta.Dimensions.Length > 1 && enrMeta.Dimensions[1] <= 0;

            ModelDiagnostics = $"TSE-BSRNN Ready | enroll_n=[{string.Join(",", enrMeta.Dimensions)}] | h=[{string.Join(",", hDims32)}] | dyn={_supportsDynamicPhraseConcat}";
        }
        catch (Exception ex)
        {
            _hBufA = [];
            _hBufB = [];
            _cBufA = [];
            _cBufB = [];
            ModelDiagnostics = $"ORT Init Error: {ex.Message}";
            DisposeStaticOrtValues();
            _runOptions?.Dispose();
            _chunkSession?.Dispose();
            _runOptions = null;
            _chunkSession = null;
            _enrollModelPath = "";
        }
    }

    private static SessionOptions CreateCompactSessionOptions()
    {
        var so = new SessionOptions
        {
            IntraOpNumThreads = 1,
            InterOpNumThreads = 1,
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
            EnableCpuMemArena = false,
            EnableMemoryPattern = true
        };
        so.AddSessionConfigEntry("session.intra_op.allow_spinning", "0");
        so.AddSessionConfigEntry("session.inter_op.allow_spinning", "0");
        return so;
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
    /// Enrolls user's voice from a 48 kHz mono recording (6..20 seconds) by lazily loading enroll.onnx
    /// and immediately unloading it once the speaker embedding tensors are computed.
    /// </summary>
    public (bool Success, string Message, NeuralVoiceEnrollment Enrollment) CreateEnrollmentFrom48kAudio(ReadOnlySpan<float> audio48k)
    {
        var empty = new NeuralVoiceEnrollment();
        if (!IsModelLoaded || string.IsNullOrEmpty(_enrollModelPath) || !File.Exists(_enrollModelPath))
            return (false, SoloVoice.Services.Loc.Get("err_enroll_missing"), empty);

        // Downsample 48 kHz -> 16 kHz cleanly
        int len16k = audio48k.Length / 3;
        if (len16k < PhraseSamples16k)
            return (false, SoloVoice.Services.Loc.Get("enr_short_err"), empty);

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
            return (false, SoloVoice.Services.Loc.Get("enr_quiet_err"), empty);
        }

        int maxPhrases = _supportsDynamicPhraseConcat ? Math.Clamp(len16k / PhraseSamples16k, 1, 4) : 1;
        List<float[]> phrases = ExtractActive3SecPhrases(pcm16k, maxPhrases);

        var enrNList = new List<(float[] Data, int[] Shape)>(phrases.Count);
        var kList = new List<(float[] Data, int[] Shape)>(phrases.Count);
        var vList = new List<(float[] Data, int[] Shape)>(phrases.Count);

        // Lazily load enroll.onnx ONLY for this 1-second enrollment pass, then dispose immediately to save ~90 MB RAM!
        using (var so = CreateCompactSessionOptions())
        {
            so.EnableCpuMemArena = false; // Zero persistent arena retention for one-shot enrollment
            using var enrollSession = new InferenceSession(_enrollModelPath, so);

            foreach (float[] phrase in phrases)
            {
                var inputTensor = new DenseTensor<float>(phrase, [1, PhraseSamples16k]);
                var inputs = new List<NamedOnnxValue>(1)
                {
                    NamedOnnxValue.CreateFromTensor("enroll", inputTensor)
                };

                using var results = enrollSession.Run(inputs);

                var tEnr = results.First(r => r.Name == "enroll_n").AsTensor<float>();
                var tK = results.First(r => r.Name == "k").AsTensor<float>();
                var tV = results.First(r => r.Name == "v").AsTensor<float>();

                enrNList.Add((tEnr.ToArray(), tEnr.Dimensions.ToArray()));
                kList.Add((tK.ToArray(), tK.Dimensions.ToArray()));
                vList.Add((tV.ToArray(), tV.Dimensions.ToArray()));
            }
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
        GC.Collect(1, GCCollectionMode.Optimized, blocking: false);
        return (true, SoloVoice.Services.Loc.Get("enr_ok_msg"), enrollment);
    }

    public void ApplyEnrollment(NeuralVoiceEnrollment? enrollment)
    {
        lock (_streamLock)
        {
            DisposeEnrollmentOrtValuesLocked();

            if (enrollment == null || !enrollment.IsEnrolled || !IsModelLoaded ||
                _wavOrt == null || _framesOutOrt == null ||
                _hOrtA == null || _hOrtB == null || _cOrtA == null || _cOrtB == null ||
                enrollment.EnrollNData.Length == 0 || enrollment.KData.Length == 0 || enrollment.VData.Length == 0)
            {
                _hasEnrollment = false;
                return;
            }

            _pinnedEnrN = GC.AllocateArray<float>(enrollment.EnrollNData.Length, pinned: true);
            Array.Copy(enrollment.EnrollNData, _pinnedEnrN, _pinnedEnrN.Length);

            _pinnedK = GC.AllocateArray<float>(enrollment.KData.Length, pinned: true);
            Array.Copy(enrollment.KData, _pinnedK, _pinnedK.Length);

            _pinnedV = GC.AllocateArray<float>(enrollment.VData.Length, pinned: true);
            Array.Copy(enrollment.VData, _pinnedV, _pinnedV.Length);

            _enrollNOrt = OrtValue.CreateTensorValueFromMemory(
                OrtMemoryInfo.DefaultInstance,
                _pinnedEnrN.AsMemory(),
                enrollment.EnrollNShape.Select(d => (long)d).ToArray());

            _kOrt = OrtValue.CreateTensorValueFromMemory(
                OrtMemoryInfo.DefaultInstance,
                _pinnedK.AsMemory(),
                enrollment.KShape.Select(d => (long)d).ToArray());

            _vOrt = OrtValue.CreateTensorValueFromMemory(
                OrtMemoryInfo.DefaultInstance,
                _pinnedV.AsMemory(),
                enrollment.VShape.Select(d => (long)d).ToArray());

            // Pre-build ping-pong OrtValue binding arrays so RunStep16kLocked allocates 0 bytes & copies 0 LSTM floats!
            _inputsAB = [_wavOrt, _enrollNOrt, _kOrt, _vOrt, _hOrtA, _cOrtA];
            _outputsAB = [_framesOutOrt, _hOrtB, _cOrtB];

            _inputsBA = [_wavOrt, _enrollNOrt, _kOrt, _vOrt, _hOrtB, _cOrtB];
            _outputsBA = [_framesOutOrt, _hOrtA, _cOrtA];

            Array.Clear(_hBufA, 0, _hBufA.Length);
            Array.Clear(_hBufB, 0, _hBufB.Length);
            Array.Clear(_cBufA, 0, _cBufA.Length);
            Array.Clear(_cBufB, 0, _cBufB.Length);
            _pingPongUseA = true;

            Array.Clear(_stftHistory16k, 0, _stftHistory16k.Length);
            Array.Clear(_olaBuf16k, 0, _olaBuf16k.Length);
            Array.Clear(_envBuf16k, 0, _envBuf16k.Length);
            _hasEnrollment = true;

            // Warm-start LSTM state (h, c) on 0.4s silence + enrolled user voice + 0.3s silence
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
        Array.Copy(_win2, Hop16k, _envBuf16k, 0, Hop16k);
    }

    private void WarmStartLstmLocked(float[] warmupVoice16k)
    {
        if (_chunkSession == null || _inputsAB == null)
            return;

        ResetOverlapAddBuffers();
        Span<float> step = stackalloc float[Step16k];
        Span<float> discard = stackalloc float[Step16k];

        step.Clear();
        for (int i = 0; i < 10; i++)
            RunStep16kLocked(step, discard);

        if (warmupVoice16k is { Length: >= Step16k })
        {
            int steps = warmupVoice16k.Length / Step16k;
            for (int i = 0; i < steps; i++)
                RunStep16kLocked(warmupVoice16k.AsSpan(i * Step16k, Step16k), discard);
        }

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

            // Zero-shift double-mirrored ring buffer for 3:1 symmetric polyphase FIR decimation (48 kHz -> 16 kHz)
            int head = (_downRingHead - 1) & 31;
            _downRingHead = head;
            _downRing[head] = x;
            _downRing[head + 32] = x;

            _downPhase++;
            if (_downPhase == 3)
            {
                _downPhase = 0;
                // Exploit linear-phase symmetry (_firCoeffs[k] == _firCoeffs[30 - k]): 16 multiplies instead of 31!
                float sum = _downRing[head + 15] * _firCoeffs[15];
                for (int k = 0; k < 15; k++)
                {
                    sum += (_downRing[head + k] + _downRing[head + 30 - k]) * _firCoeffs[k];
                }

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

        lock (_streamLock)
        {
            if (_hasEnrollment)
                RunStep16kLocked(_in16kStage, out16k);
            else
                _in16kStage.AsSpan().CopyTo(out16k);
        }

        float outSq = 1e-9f;
        float alignedInSq = 1e-9f;
        for (int i = 0; i < Step16k; i++)
        {
            outSq += out16k[i] * out16k[i];
            alignedInSq += _stftHistory16k[i] * _stftHistory16k[i];
        }

        float energyRatio = Math.Clamp(MathF.Sqrt(outSq / alignedInSq), 0f, 1.2f);
        _smoothedPresenceRatio = 0.55f * _smoothedPresenceRatio + 0.45f * Math.Min(1f, energyRatio);

        float effectiveWet, effectiveDry, airGain, airScale;
        if (hardMaxMode)
        {
            effectiveWet = wet;
            effectiveDry = dry;
            airGain = _smoothedPresenceRatio * _smoothedPresenceRatio;
            airScale = 0.85f;
        }
        else
        {
            float naturalVoiceRelief = Math.Clamp((_smoothedPresenceRatio - 0.48f) / 0.42f, 0f, 1f) * 0.14f;
            effectiveWet = Math.Clamp(wet - naturalVoiceRelief * wet, 0f, 0.99f);
            effectiveDry = 1.0f - effectiveWet;
            airGain = Math.Clamp(_smoothedPresenceRatio * 1.05f, 0f, 1f);
            airScale = 0.62f;
        }

        const int airDelaySamples = Hop48k + 15;
        float airMixFactor = (airGain * effectiveWet + effectiveDry) * airScale;

        for (int i = 0; i < Step16k; i++)
        {
            float blended16k = out16k[i] * effectiveWet + _stftHistory16k[i] * effectiveDry;

            // Zero-shift double-mirrored 16-slot ring buffer for 1:3 polyphase FIR interpolation
            int uHead = (_upRingHead - 1) & 15;
            _upRingHead = uHead;
            _upRing16k[uHead] = blended16k;
            _upRing16k[uHead + 16] = blended16k;

            for (int phase = 0; phase < 3; phase++)
            {
                float interp = 0f;
                int tapIdx = phase;
                int histIdx = uHead;
                while (tapIdx < FirTaps)
                {
                    interp += _upRing16k[histIdx] * _firCoeffs[tapIdx];
                    tapIdx += 3;
                    histIdx++;
                }
                float lowBand48k = interp * 3.0f;

                int sampleOffsetInStep = Step48k - (i * 3 + phase);
                int delayedAirIdx = (_airDelayWrite - airDelaySamples - sampleOffsetInStep) & (_airDelayRing.Length - 1);
                float finalSample = lowBand48k + _airDelayRing[delayedAirIdx] * airMixFactor;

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
        if (_chunkSession == null || _runOptions == null ||
            _inputsAB == null || _outputsAB == null || _inputsBA == null || _outputsBA == null)
        {
            newStep16k.CopyTo(isolatedStep16k);
            return;
        }

        // Update pinned _stftHistory16k in-place (768 samples -> k = 2 frames)
        Array.Copy(_stftHistory16k, Step16k, _stftHistory16k, 0, Hop16k);
        newStep16k.CopyTo(_stftHistory16k.AsSpan(Hop16k, Step16k));

        // Zero-allocation, zero-copy ONNX inference with ping-pong LSTM state buffers!
        if (_pingPongUseA)
            _chunkSession.Run(_runOptions, ChunkInputNames, _inputsAB, ChunkOutputNames, _outputsAB);
        else
            _chunkSession.Run(_runOptions, ChunkInputNames, _inputsBA, ChunkOutputNames, _outputsBA);

        _pingPongUseA = !_pingPongUseA;

        // SIMD-vectorized overlap-add of k=2 frames (each of length Nfft=512) at offsets 0 and 256
        int vecWidth = Vector<float>.Count;
        for (int j = 0; j < FramesPerInference; j++)
        {
            int olaOffset = j * Hop16k;
            int srcOffset = j * Nfft;
            int n = 0;
            for (; n <= Nfft - vecWidth; n += vecWidth)
            {
                var vOla = new Vector<float>(_olaBuf16k, olaOffset + n) + new Vector<float>(_framesOutBuf, srcOffset + n);
                vOla.CopyTo(_olaBuf16k, olaOffset + n);

                var vEnv = new Vector<float>(_envBuf16k, olaOffset + n) + new Vector<float>(_win2, n);
                vEnv.CopyTo(_envBuf16k, olaOffset + n);
            }
            for (; n < Nfft; n++)
            {
                _olaBuf16k[olaOffset + n] += _framesOutBuf[srcOffset + n];
                _envBuf16k[olaOffset + n] += _win2[n];
            }
        }

        // Emit Step16k = 512 completed samples
        for (int n = 0; n < Step16k; n++)
        {
            float denom = _envBuf16k[n] > 1e-11f ? _envBuf16k[n] : 1.0f;
            isolatedStep16k[n] = (_olaBuf16k[n] / denom) * NetworkScaleGain;
        }

        // Shift remaining 256 valid tail samples left by Step16k (512)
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

        int blockSize = 1600;
        int numBlocks = pcm16k.Length / blockSize;
        int winBlocks = PhraseSamples16k / blockSize;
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

    private void DisposeEnrollmentOrtValuesLocked()
    {
        _inputsAB = null;
        _outputsAB = null;
        _inputsBA = null;
        _outputsBA = null;

        _enrollNOrt?.Dispose();
        _kOrt?.Dispose();
        _vOrt?.Dispose();
        _enrollNOrt = null;
        _kOrt = null;
        _vOrt = null;
        _pinnedEnrN = null;
        _pinnedK = null;
        _pinnedV = null;
    }

    private void DisposeStaticOrtValues()
    {
        _wavOrt?.Dispose();
        _framesOutOrt?.Dispose();
        _hOrtA?.Dispose();
        _hOrtB?.Dispose();
        _cOrtA?.Dispose();
        _cOrtB?.Dispose();
        _wavOrt = null;
        _framesOutOrt = null;
        _hOrtA = null;
        _hOrtB = null;
        _cOrtA = null;
        _cOrtB = null;
    }

    public void Dispose()
    {
        lock (_streamLock)
        {
            _hasEnrollment = false;
            DisposeEnrollmentOrtValuesLocked();
            DisposeStaticOrtValues();
            _runOptions?.Dispose();
            _chunkSession?.Dispose();
        }
    }
}
