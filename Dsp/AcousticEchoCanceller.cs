namespace SoloVoice.Dsp;

/// <summary>
/// Real-time 48 kHz Acoustic Echo Canceller (AEC) and System-Audio Loopback Suppressor.
/// When enabled in Settings, actively suppresses all audio playing through Windows speakers
/// (system sounds, YouTube, music, games, incoming call voices) across ALL isolation modes
/// (Soft, Balanced, Maximum, Custom) using:
///   1. Hybrid Multi-Band Log-Onset + Differential-Phase GCC-PHAT delay tracking (0..240 ms,
///      immune to Windows Audio Enhancements / Spatial Sound phase shifts and room reflections).
///   2. 16-partition (85.3 ms) Double-Talk-Safe Partitioned Block Frequency-Domain Adaptive Filter (PBFDAF).
///   3. Wide-window early-reflection shadow + 250 ms room-reverb tail + speaker-harmonic post-filter.
/// When disabled in Settings (e.g. for headphone users), runs in 100% transparent unity pass-through.
/// </summary>
public sealed class AcousticEchoCanceller
{
    public const int SampleRate = 48000;
    public const int FftSize = 512;
    public const int HopSize = 256; // 5.33 ms hop matching VoiceIsolationProcessor
    public const int NumBins = FftSize / 2 + 1; // 257 bins (93.75 Hz spacing)

    private const int HistoryFrames = 64; // 341.3 ms ring buffer (power of 2)
    private const int HistoryMask = HistoryFrames - 1;
    private const int NumPartitions = 24; // 128.0 ms active linear room impulse response filter
    private const int MaxLagHops = 38;    // 0..203 ms bulk delay search + 128 ms tail = 331 ms total span (38 + 24 < 64)
    private const int NumBands = 16;
    private const float InitialCouplingPrior = 0.28f; // Immediate speaker protection from frame #0

    // 16 perceptual ERB-like bin boundaries covering 0..24 kHz (indices into 0..257)
    private static readonly int[] BandEdges =
    [
        1, 3, 5, 8, 11, 15, 20, 26, 34, 44, 57, 74, 96, 126, 166, 212, NumBins
    ];

    private static readonly float[] EarlyWindowWeights =
    [
        0.85f, 1.00f, 1.00f, 0.96f, 0.90f, 0.82f, 0.72f, 0.62f, 0.52f, 0.42f
    ];

    // Precomputed sqrt-Hann (sine) window: w[n]^2 + w[n + 256]^2 == 1.000000 for exact WOLA unity reconstruction
    private readonly float[] _window = new float[FftSize];
    private readonly float[] _twiddleCos = new float[FftSize / 2];
    private readonly float[] _twiddleSin = new float[FftSize / 2];
    private readonly int[] _bitRev = new int[FftSize];

    // Sliding 512-sample analysis buffers & 512-sample synthesis overlap-add accumulator
    private readonly float[] _micInHist = new float[FftSize];
    private readonly float[] _refInHist = new float[FftSize];
    private readonly float[] _synthOla = new float[FftSize];

    // Scratch FFT buffers
    private readonly float[] _fftRe = new float[FftSize];
    private readonly float[] _fftIm = new float[FftSize];
    private readonly float[] _micRe = new float[NumBins];
    private readonly float[] _micIm = new float[NumBins];
    private readonly float[] _errRe = new float[NumBins];
    private readonly float[] _errIm = new float[NumBins];
    private readonly float[] _estRe = new float[NumBins];
    private readonly float[] _estIm = new float[NumBins];

    // Circular history of far-end speaker STFT spectra [HistoryFrames * NumBins] & band powers [HistoryFrames * NumBands]
    private readonly float[] _refSpecRe = new float[HistoryFrames * NumBins];
    private readonly float[] _refSpecIm = new float[HistoryFrames * NumBins];
    private readonly float[] _refBandHist = new float[HistoryFrames * NumBands];
    private readonly float[] _refBandOnsetHist = new float[HistoryFrames * NumBands];
    private readonly float[] _prevRefBandLog = new float[NumBands];
    private readonly float[] _prevMicBandLog = new float[NumBands];
    private readonly float[] _curMicBandOnset = new float[NumBands];
    private readonly float[] _refFramePower = new float[HistoryFrames];
    private int _histHead;

    // Partitioned frequency-domain adaptive filter weights [NumPartitions * NumBins]
    private readonly float[] _wRe = new float[NumPartitions * NumBins];
    private readonly float[] _wIm = new float[NumPartitions * NumBins];

    // Hybrid delay estimator state
    private readonly float[] _lagCoherenceScore = new float[MaxLagHops + 1];
    private readonly float[] _unitMicRe = new float[128];
    private readonly float[] _unitMicIm = new float[128];
    private int _anchorLagHops = 3;
    private int _pendingBestLag = 3;
    private int _pendingLagStreak;

    // Per-bin smoothed power & gain state
    private readonly float[] _smoothMicPow = new float[NumBins];
    private readonly float[] _smoothErrPow = new float[NumBins];
    private readonly float[] _smoothGain = new float[NumBins];

    // Per-band acoustic coupling, linear misadjustment ratio, and room reverb tail state
    private readonly float[] _bandCouplingGain = new float[NumBands];
    private readonly float[] _bandLinearMisadj = new float[NumBands];
    private readonly float[] _bandReverbPsd = new float[NumBands];
    private readonly float[] _bandTargetGain = new float[NumBands];

    private float _smoothedDoubleTalkProb;
    private float _peakSpeakerMicShadow;
    private int _dtOnsetStreak;
    private int _farEndSilentHops = 1000;
    private float _lastEchoReductionDb;
    private bool _isFarEndActive;
    private bool _isFarEndOnlySuppressed;

    public int EstimatedDelayMs => (int)MathF.Round((_anchorLagHops + 1) * (HopSize * 1000f / SampleRate));
    public float LastEchoReductionDb => _lastEchoReductionDb;
    public bool IsFarEndActive => _isFarEndActive;
    public bool IsFarEndOnlySuppressed => _isFarEndOnlySuppressed;

    public AcousticEchoCanceller()
    {
        for (int n = 0; n < FftSize; n++)
        {
            _window[n] = MathF.Sin(MathF.PI * (n + 0.5f) / FftSize);
        }

        for (int k = 0; k < FftSize / 2; k++)
        {
            double angle = -2.0 * Math.PI * k / FftSize;
            _twiddleCos[k] = (float)Math.Cos(angle);
            _twiddleSin[k] = (float)Math.Sin(angle);
        }

        const int bits = 9; // log2(512)
        for (int i = 0; i < FftSize; i++)
        {
            int rev = 0;
            int val = i;
            for (int b = 0; b < bits; b++)
            {
                rev = (rev << 1) | (val & 1);
                val >>= 1;
            }
            _bitRev[i] = rev;
        }

        Array.Fill(_smoothGain, 1.0f);
        Array.Fill(_bandTargetGain, 1.0f);
        Array.Fill(_bandCouplingGain, InitialCouplingPrior);
        Array.Fill(_bandLinearMisadj, 1.0f);
        Array.Fill(_prevRefBandLog, -20f);
        Array.Fill(_prevMicBandLog, -20f);
    }

    public void Reset()
    {
        Array.Clear(_micInHist);
        Array.Clear(_refInHist);
        Array.Clear(_synthOla);
        Array.Clear(_refSpecRe);
        Array.Clear(_refSpecIm);
        Array.Clear(_refBandHist);
        Array.Clear(_refBandOnsetHist);
        Array.Clear(_curMicBandOnset);
        Array.Clear(_refFramePower);
        Array.Clear(_wRe);
        Array.Clear(_wIm);
        Array.Clear(_lagCoherenceScore);
        Array.Clear(_smoothMicPow);
        Array.Clear(_smoothErrPow);
        Array.Clear(_bandReverbPsd);
        Array.Fill(_smoothGain, 1.0f);
        Array.Fill(_bandTargetGain, 1.0f);
        Array.Fill(_bandCouplingGain, InitialCouplingPrior);
        Array.Fill(_bandLinearMisadj, 1.0f);
        Array.Fill(_prevRefBandLog, -20f);
        Array.Fill(_prevMicBandLog, -20f);
        _histHead = 0;
        _anchorLagHops = 3;
        _pendingBestLag = 3;
        _pendingLagStreak = 0;
        _smoothedDoubleTalkProb = 0f;
        _peakSpeakerMicShadow = 0f;
        _dtOnsetStreak = 0;
        _farEndSilentHops = 1000;
        _lastEchoReductionDb = 0f;
        _isFarEndActive = false;
        _isFarEndOnlySuppressed = false;
    }

    /// <summary>
    /// Processes one 256-sample (5.33 ms @ 48 kHz) hop of microphone and WASAPI loopback speaker reference.
    /// When enabled == false (unchecked in Settings, e.g. headphones), runs in 100% transparent unity pass-through.
    /// </summary>
    public void ProcessHop(
        ReadOnlySpan<float> micHop,
        ReadOnlySpan<float> speakerRefHop,
        Span<float> cleanOutHop,
        bool enabled,
        bool pauseAdaptation = false)
    {
        Array.Copy(_micInHist, HopSize, _micInHist, 0, HopSize);
        Array.Copy(_refInHist, HopSize, _refInHist, 0, HopSize);

        float refHopEnergy = 0f;
        float micHopEnergy = 0f;
        for (int i = 0; i < HopSize; i++)
        {
            float m = micHop[i];
            float r = i < speakerRefHop.Length ? speakerRefHop[i] : 0f;
            _micInHist[HopSize + i] = m;
            _refInHist[HopSize + i] = r;
            refHopEnergy += r * r;
            micHopEnergy += m * m;
        }

        // 1. Forward 512-pt windowed FFT of Far-End Speaker Reference -> store into circular history
        for (int n = 0; n < FftSize; n++)
        {
            _fftRe[n] = _refInHist[n] * _window[n];
            _fftIm[n] = 0f;
        }
        Fft512(_fftRe, _fftIm);

        int headSpecOffset = _histHead * NumBins;
        int headBandOffset = _histHead * NumBands;
        float refBandEnergy = 0f;
        for (int k = 0; k < NumBins; k++)
        {
            float re = _fftRe[k];
            float im = _fftIm[k];
            _refSpecRe[headSpecOffset + k] = re;
            _refSpecIm[headSpecOffset + k] = im;
            if (k >= 2 && k <= 120)
                refBandEnergy += re * re + im * im;
        }
        _refFramePower[_histHead] = refBandEnergy;

        for (int b = 0; b < NumBands; b++)
        {
            int kStart = BandEdges[b];
            int kEnd = BandEdges[b + 1];
            float bPow = 0f;
            for (int k = kStart; k < kEnd; k++)
            {
                float re = _refSpecRe[headSpecOffset + k];
                float im = _refSpecIm[headSpecOffset + k];
                bPow += re * re + im * im;
            }
            _refBandHist[headBandOffset + b] = bPow;
            float logP = MathF.Log(bPow + 1e-6f);
            float onset = Math.Max(0f, logP - _prevRefBandLog[b]);
            _prevRefBandLog[b] = 0.65f * _prevRefBandLog[b] + 0.35f * logP;
            _refBandOnsetHist[headBandOffset + b] = onset;
        }

        // Detect active speaker playback above digital dither (-72 dBFS)
        if (refHopEnergy > 1e-9f || refBandEnergy > 1e-5f)
            _farEndSilentHops = 0;
        else if (_farEndSilentHops < 10000)
            _farEndSilentHops++;

        // 2. Forward 512-pt windowed FFT of Near-End Microphone
        for (int n = 0; n < FftSize; n++)
        {
            _fftRe[n] = _micInHist[n] * _window[n];
            _fftIm[n] = 0f;
        }
        Fft512(_fftRe, _fftIm);
        for (int k = 0; k < NumBins; k++)
        {
            _micRe[k] = _fftRe[k];
            _micIm[k] = _fftIm[k];
        }

        for (int b = 0; b < NumBands; b++)
        {
            int kStart = BandEdges[b];
            int kEnd = BandEdges[b + 1];
            float mPow = 0f;
            for (int k = kStart; k < kEnd; k++)
                mPow += _micRe[k] * _micRe[k] + _micIm[k] * _micIm[k];
            float logM = MathF.Log(mPow + 1e-6f);
            _curMicBandOnset[b] = Math.Max(0f, logM - _prevMicBandLog[b]);
            _prevMicBandLog[b] = 0.65f * _prevMicBandLog[b] + 0.35f * logM;
        }

        // Active through 96 hops (~512 ms) after speaker playback stops to catch full room reverberation decay!
        bool aecActiveNow = enabled && !pauseAdaptation && _farEndSilentHops <= 96;
        if (!aecActiveNow)
        {
            _isFarEndActive = false;
            _isFarEndOnlySuppressed = false;
            _lastEchoReductionDb = 0f;

            for (int k = 0; k < NumBins; k++)
            {
                _smoothGain[k] = enabled ? (0.85f * _smoothGain[k] + 0.15f) : 1.0f;
                _fftRe[k] = _micRe[k];
                _fftIm[k] = _micIm[k];
            }
            SynthesizeOverlapAdd(cleanOutHop);
            _histHead = (_histHead + 1) & HistoryMask;
            return;
        }

        _isFarEndActive = true;

        // 3. Hybrid Envelope-Onset + Differential-Phase GCC-PHAT Bulk Delay Tracker (0..240 ms)
        UpdateBulkDelayEstimate(micHopEnergy);

        // 4. Stage A: 16-Partition Double-Talk-Safe Complex NLMS Frequency-Domain Adaptive Filter
        float totalMicVoicePow = 0f;
        float totalErrVoicePow = 0f;

        _errRe[0] = 0f; _errIm[0] = 0f;
        _estRe[0] = 0f; _estIm[0] = 0f;
        _errRe[NumBins - 1] = 0f; _errIm[NumBins - 1] = 0f;
        _estRe[NumBins - 1] = 0f; _estIm[NumBins - 1] = 0f;

        for (int k = 1; k < NumBins - 1; k++)
        {
            float dRe = _micRe[k];
            float dIm = _micIm[k];
            float dPow = dRe * dRe + dIm * dIm;

            float yRe = 0f;
            float yIm = 0f;
            float xTotalPow = 0f;

            for (int m = 0; m < NumPartitions; m++)
            {
                int frameIdx = (_histHead - (_anchorLagHops + m)) & HistoryMask;
                int xIdx = frameIdx * NumBins + k;
                float xRe = _refSpecRe[xIdx];
                float xIm = _refSpecIm[xIdx];
                xTotalPow += xRe * xRe + xIm * xIm;

                int wIdx = m * NumBins + k;
                float wRe = _wRe[wIdx];
                float wIm = _wIm[wIdx];

                yRe += wRe * xRe - wIm * xIm;
                yIm += wRe * xIm + wIm * xRe;
            }

            float eRe = dRe - yRe;
            float eIm = dIm - yIm;
            float ePow = eRe * eRe + eIm * eIm;

            _smoothMicPow[k] = 0.88f * _smoothMicPow[k] + 0.12f * dPow;
            _smoothErrPow[k] = 0.88f * _smoothErrPow[k] + 0.12f * ePow;

            // Two-path divergence protection: never allow linear filter to amplify mic energy
            if (ePow > dPow * 1.40f && _smoothErrPow[k] > _smoothMicPow[k] * 1.10f)
            {
                eRe = dRe;
                eIm = dIm;
                ePow = dPow;
                yRe = 0f;
                yIm = 0f;
                for (int m = 0; m < NumPartitions; m++)
                {
                    int wIdx = m * NumBins + k;
                    _wRe[wIdx] *= 0.85f;
                    _wIm[wIdx] *= 0.85f;
                }
            }

            _estRe[k] = yRe;
            _estIm[k] = yIm;
            _errRe[k] = eRe;
            _errIm[k] = eIm;

            if (k >= 2 && k <= 90)
            {
                totalMicVoicePow += dPow;
                totalErrVoicePow += ePow;
            }

            // Valin/SpeexDSP double-talk-protected normalized step size
            if (xTotalPow > 1e-6f)
            {
                float mu = 0.36f / (xTotalPow + 2.2f * ePow + 1e-5f);
                for (int m = 0; m < NumPartitions; m++)
                {
                    int frameIdx = (_histHead - (_anchorLagHops + m)) & HistoryMask;
                    int xIdx = frameIdx * NumBins + k;
                    float xRe = _refSpecRe[xIdx];
                    float xIm = _refSpecIm[xIdx];

                    int wIdx = m * NumBins + k;
                    float leak = m < 5 ? 0.9999f : 0.9994f;
                    _wRe[wIdx] = _wRe[wIdx] * leak + mu * (eRe * xRe + eIm * xIm);
                    _wIm[wIdx] = _wIm[wIdx] * leak + mu * (eIm * xRe - eRe * xIm);
                }
            }
        }

        // 5. Stage B: Wide-Window Speaker Shadow + 250 ms Room Reverb Tail + Speaker Harmonic Suppressor
        Span<float> bandMicPow = stackalloc float[NumBands];
        Span<float> bandErrPow = stackalloc float[NumBands];
        Span<float> bandWinRef = stackalloc float[NumBands];
        Span<float> bandEchoPsd = stackalloc float[NumBands];
        Span<float> bandDirectCoupled = stackalloc float[NumBands];

        float sumVoiceResidualEcho = 0f;
        float sumVoiceExcessNear = 0f;
        float sumVoiceCoupledPre = 0f;
        float sumVoiceReverbPre = 0f;

        // Step 5a: Evaluate expected speaker echo (direct + early reflections + 170 ms room reverberation tail)
        // BEFORE updating coupling gains, so room reverb tails are never mistaken for user speech!
        for (int b = 0; b < NumBands; b++)
        {
            int kStart = BandEdges[b];
            int kEnd = BandEdges[b + 1];

            float dBand = 0f;
            float eBand = 0f;
            for (int k = kStart; k < kEnd; k++)
            {
                dBand += _micRe[k] * _micRe[k] + _micIm[k] * _micIm[k];
                eBand += _errRe[k] * _errRe[k] + _errIm[k] * _errIm[k];
            }

            // Sum multi-path direct + early + late room reflection energy (true room convolution energy, not single-hop max!)
            float xWindowMax = 0f;
            float xEarlySum = 0f;
            int baseStart = Math.Max(0, _anchorLagHops - 1);
            for (int w = 0; w < EarlyWindowWeights.Length; w++)
            {
                int lag = baseStart + w;
                if (lag >= HistoryFrames) break;
                int fIdx = (_histHead - lag) & HistoryMask;
                float pRef = _refBandHist[fIdx * NumBands + b];
                float weighted = pRef * EarlyWindowWeights[w];
                if (weighted > xWindowMax)
                    xWindowMax = weighted;
                xEarlySum += weighted * 0.34f;
            }
            float xEffectiveDirect = Math.Max(xWindowMax, xEarlySum);

            // Sum late room reverberation energy continuously from the end of EarlyWindowWeights (w = 10 .. 32 -> 53..170 ms, ZERO gap!)
            float xLateSum = 0f;
            for (int w = EarlyWindowWeights.Length; w <= 32; w++)
            {
                int lag = baseStart + w;
                if (lag >= HistoryFrames) break;
                int fIdx = (_histHead - lag) & HistoryMask;
                float decayWeight = 0.22f * MathF.Pow(0.92f, w - EarlyWindowWeights.Length);
                xLateSum += _refBandHist[fIdx * NumBands + b] * decayWeight;
            }

            float coupledDirect = _bandCouplingGain[b] * xEffectiveDirect;
            float postLinearDirect = coupledDirect * _bandLinearMisadj[b];
            float projectedReverb = Math.Max(
                0.91f * _bandReverbPsd[b],
                Math.Max(_bandCouplingGain[b] * xLateSum, postLinearDirect * 0.30f));

            float nlHarmonic = b >= 2
                ? 0.045f * bandDirectCoupled[b - 1] + 0.02f * bandDirectCoupled[b - 2]
                : (b == 1 ? 0.04f * bandDirectCoupled[0] : 0f);

            bandMicPow[b] = dBand;
            bandErrPow[b] = eBand;
            bandWinRef[b] = xEffectiveDirect;
            bandDirectCoupled[b] = coupledDirect;
            _bandReverbPsd[b] = projectedReverb;
            bandEchoPsd[b] = postLinearDirect + projectedReverb + nlHarmonic;

            if (b >= 1 && b <= 11) // 180 Hz .. 7000 Hz core speech range
            {
                sumVoiceCoupledPre += coupledDirect;
                sumVoiceReverbPre += projectedReverb;
                sumVoiceResidualEcho += bandEchoPsd[b];
                sumVoiceExcessNear += Math.Max(0f, eBand - 1.50f * bandEchoPsd[b]);
            }
        }

        // Step 5b: Detect Double-Talk using BOTH room-shadow excess AND Stage A linear-cancellation survival ratio (P_E / P_D):
        // Speaker echo is cancelled by Stage A (low errToMicRatio), whereas user voice survives Stage A untouched (high errToMicRatio)!
        float instantDtProb = 0f;
        float nearToEchoRatio = sumVoiceExcessNear / (sumVoiceResidualEcho + 1e-6f);
        float errToMicRatio = totalErrVoicePow / (totalMicVoicePow + 1e-7f);
        float avgMisadj = 0f;
        for (int b = 2; b <= 9; b++)
            avgMisadj += _bandLinearMisadj[b];
        avgMisadj /= 8f;

        float fullRoomShadow = Math.Max(sumVoiceCoupledPre, sumVoiceReverbPre * 1.35f);
        _peakSpeakerMicShadow = Math.Max(_peakSpeakerMicShadow * 0.955f, fullRoomShadow);

        bool linearStageConverged = avgMisadj < 0.52f;
        bool exceedsValleyAndDirectShadow = totalMicVoicePow > Math.Max(fullRoomShadow * 2.25f, _peakSpeakerMicShadow * 0.78f);
        bool isGenuineNearEndSpeech = exceedsValleyAndDirectShadow &&
                                      (!linearStageConverged || errToMicRatio > Math.Max(0.45f, avgMisadj * 1.75f));

        if (isGenuineNearEndSpeech && nearToEchoRatio > 0.90f)
        {
            _dtOnsetStreak++;
            if (_dtOnsetStreak >= 2 || _smoothedDoubleTalkProb > 0.25f)
            {
                instantDtProb = Math.Clamp((nearToEchoRatio - 0.90f) / 1.4f, 0f, 1f);
            }
        }
        else
        {
            _dtOnsetStreak = 0;
        }

        float dtRate = instantDtProb > _smoothedDoubleTalkProb ? 0.72f : 0.12f;
        _smoothedDoubleTalkProb += dtRate * (instantDtProb - _smoothedDoubleTalkProb);

        // Step 5c: Adapt speaker-to-mic coupling gain G_b and linear residual ratio ONLY during confirmed speaker-only single-talk!
        if (instantDtProb < 0.12f && _smoothedDoubleTalkProb < 0.18f)
        {
            for (int b = 0; b < NumBands; b++)
            {
                float xWin = bandWinRef[b];
                if (xWin <= 1e-5f)
                    continue;

                float dBand = bandMicPow[b];
                float eBand = bandErrPow[b];
                float measuredGain = Math.Clamp(dBand / (xWin + 1e-7f), 0.04f, 8.0f);
                float rate = measuredGain > _bandCouplingGain[b] ? 0.20f : 0.05f;
                _bandCouplingGain[b] += rate * (measuredGain - _bandCouplingGain[b]);

                if (dBand > 1e-6f)
                {
                    float instantMisadj = Math.Clamp(eBand / (dBand + 1e-7f), 0.05f, 1.0f);
                    _bandLinearMisadj[b] = 0.78f * _bandLinearMisadj[b] + 0.22f * instantMisadj;
                }
            }
        }

        _isFarEndOnlySuppressed = _smoothedDoubleTalkProb < 0.22f && (sumVoiceCoupledPre > 1e-6f || sumVoiceResidualEcho > 1e-6f);

        // Perceptual band suppression gains:
        // - Speaker-only (no near-end user speech): -62 dB floor (0.0008f) -> completely silent across Soft, Balanced & Max!
        // - Double-talk (user speaking over speakers): Stage A cancels linear echo while Wiener post-filter preserves user voice
        float minFloor = 0.0008f + 0.52f * _smoothedDoubleTalkProb;
        float overSubtract = 4.4f - 3.55f * _smoothedDoubleTalkProb;

        for (int b = 0; b < NumBands; b++)
        {
            float echo = bandEchoPsd[b];
            float err = bandErrPow[b];

            if (echo <= 1e-10f)
            {
                _bandTargetGain[b] = _isFarEndOnlySuppressed ? 0.02f : 1.0f;
                continue;
            }

            float cleanEst = Math.Max(0f, err - overSubtract * echo);
            float xi = cleanEst / (echo + 1e-9f);
            float wiener = xi / (xi + 1.0f);
            _bandTargetGain[b] = Math.Clamp(wiener, minFloor, 1.0f);
        }

        // In speaker-only single-talk (user silent while speakers play), enforce full-spectrum broadband gate
        // so high-frequency transients, YouTube consonants, or Windows notification chimes never poke through!
        if (_isFarEndOnlySuppressed)
        {
            float avgMidGain = 0f;
            for (int b = 1; b <= 10; b++)
                avgMidGain += _bandTargetGain[b];
            avgMidGain /= 10f;

            float broadbandCap = Math.Clamp(Math.Min(0.0035f, avgMidGain * 0.45f), 0.0008f, 0.015f);
            for (int b = 0; b < NumBands; b++)
                _bandTargetGain[b] = Math.Min(_bandTargetGain[b], broadbandCap);
        }

        // Interpolate band gains smoothly across all 257 FFT bins and apply to linear error spectrum E(k)
        float postVoicePow = 0f;
        _fftRe[0] = 0f;
        _fftIm[0] = 0f;
        _fftRe[NumBins - 1] = 0f;
        _fftIm[NumBins - 1] = 0f;

        for (int b = 0; b < NumBands; b++)
        {
            int kStart = BandEdges[b];
            int kEnd = BandEdges[b + 1];
            float gCur = _bandTargetGain[b];
            float gNext = b + 1 < NumBands ? _bandTargetGain[b + 1] : gCur;
            float invSpan = 1f / Math.Max(1, kEnd - kStart);

            for (int k = kStart; k < kEnd && k < NumBins - 1; k++)
            {
                float frac = (k - kStart) * invSpan;
                float targetG = gCur + frac * (gNext - gCur);
                float rate = targetG < _smoothGain[k] ? 0.78f : 0.24f;
                float g = _smoothGain[k] + rate * (targetG - _smoothGain[k]);
                _smoothGain[k] = g;

                float outRe = _errRe[k] * g;
                float outIm = _errIm[k] * g;
                _fftRe[k] = outRe;
                _fftIm[k] = outIm;

                if (k >= 2 && k <= 90)
                    postVoicePow += outRe * outRe + outIm * outIm;
            }
        }

        _lastEchoReductionDb = totalMicVoicePow > 1e-7f
            ? Math.Clamp(10f * MathF.Log10((totalMicVoicePow + 1e-9f) / (postVoicePow + 1e-9f)), 0f, 75f)
            : 0f;

        // 6. Inverse 512-pt FFT + sqrt-Hann WOLA synthesis
        SynthesizeOverlapAdd(cleanOutHop);
        _histHead = (_histHead + 1) & HistoryMask;
    }

    private void UpdateBulkDelayEstimate(float micHopEnergy)
    {
        if (micHopEnergy < 1e-8f)
            return;

        const int kMin = 3;   // ~280 Hz
        const int kMax = 116; // ~10.8 kHz
        const int numPairs = kMax - kMin;

        float maxMicMag = 0f;
        for (int k = kMin; k <= kMax; k++)
        {
            float mag = MathF.Sqrt(_micRe[k] * _micRe[k] + _micIm[k] * _micIm[k]);
            if (mag > maxMicMag) maxMicMag = mag;
        }
        if (maxMicMag < 1e-4f)
            return;

        float micMagFloor = Math.Max(1e-4f, maxMicMag * 0.015f);
        int activeMicBins = 0;
        for (int k = kMin; k <= kMax; k++)
        {
            float dr = _micRe[k];
            float di = _micIm[k];
            float mag = MathF.Sqrt(dr * dr + di * di);
            if (mag >= micMagFloor)
            {
                float inv = 1f / mag;
                _unitMicRe[k] = dr * inv;
                _unitMicIm[k] = di * inv;
                activeMicBins++;
            }
            else
            {
                _unitMicRe[k] = 0f;
                _unitMicIm[k] = 0f;
            }
        }

        float micOnsetNormSq = 0f;
        for (int b = 1; b <= 12; b++)
            micOnsetNormSq += _curMicBandOnset[b] * _curMicBandOnset[b];
        float micOnsetNorm = MathF.Sqrt(micOnsetNormSq);

        float bestInstantScore = 0f;
        int bestInstantLag = _anchorLagHops + 1;
        float bestInstantDeltaHops = 0f;

        float bestSmoothScore = 0f;
        float sumSmoothScore = 0f;
        int bestSmoothLag = _anchorLagHops + 1;

        for (int lag = 0; lag <= MaxLagHops; lag++)
        {
            int frameIdx = (_histHead - lag) & HistoryMask;
            if (_refFramePower[frameIdx] < 1e-4f)
            {
                _lagCoherenceScore[lag] *= 0.96f;
                sumSmoothScore += _lagCoherenceScore[lag];
                if (_lagCoherenceScore[lag] > bestSmoothScore)
                {
                    bestSmoothScore = _lagCoherenceScore[lag];
                    bestSmoothLag = lag;
                }
                continue;
            }

            // (A) Phase-insensitive Multi-Band Log-Onset Correlation (works even through Spatial Sound / Realtek APOs / heavy room reverb)
            float onsetScore = 0f;
            if (micOnsetNorm > 0.25f)
            {
                int refBandBase = frameIdx * NumBands;
                float dot = 0f;
                float refNormSq = 0f;
                for (int b = 1; b <= 12; b++)
                {
                    float ro = _refBandOnsetHist[refBandBase + b];
                    dot += _curMicBandOnset[b] * ro;
                    refNormSq += ro * ro;
                }
                if (refNormSq > 0.06f)
                {
                    onsetScore = (dot / (micOnsetNorm * MathF.Sqrt(refNormSq) + 1e-5f)) * 0.65f;
                }
            }

            // (B) Shift-invariant Differential-Phase GCC-PHAT (sub-hop precision on direct acoustic arrival)
            float phat = 0f;
            float deltaHops = 0f;
            if (activeMicBins >= 10)
            {
                int baseIdx = frameIdx * NumBins;
                float prevUr = 0f;
                float prevUi = 0f;
                bool hasPrev = false;
                float diffSumRe = 0f;
                float diffSumIm = 0f;
                int validPairs = 0;

                for (int k = kMin; k <= kMax; k++)
                {
                    float mr = _unitMicRe[k];
                    float mi = _unitMicIm[k];
                    if (mr == 0f && mi == 0f)
                    {
                        hasPrev = false;
                        continue;
                    }

                    float xr = _refSpecRe[baseIdx + k];
                    float xi = _refSpecIm[baseIdx + k];
                    float xMagSq = xr * xr + xi * xi;
                    if (xMagSq <= 1e-7f)
                    {
                        hasPrev = false;
                        continue;
                    }

                    float invX = 1f / MathF.Sqrt(xMagSq);
                    xr *= invX;
                    xi *= invX;

                    float ur = mr * xr + mi * xi;
                    float ui = mi * xr - mr * xi;

                    if (hasPrev)
                    {
                        diffSumRe += ur * prevUr + ui * prevUi;
                        diffSumIm += ui * prevUr - ur * prevUi;
                        validPairs++;
                    }

                    prevUr = ur;
                    prevUi = ui;
                    hasPrev = true;
                }

                if (validPairs >= 12)
                {
                    float norm = MathF.Sqrt(diffSumRe * diffSumRe + diffSumIm * diffSumIm) / Math.Max(28, validPairs);
                    phat = norm * Math.Clamp((float)validPairs / (numPairs * 0.45f), 0.35f, 1.0f);
                    float angle = MathF.Atan2(diffSumIm, diffSumRe);
                    float deltaSamples = -angle * (FftSize / (2f * MathF.PI));
                    deltaHops = deltaSamples / HopSize;
                }
            }

            float combined = Math.Max(phat, onsetScore);
            if (combined > bestInstantScore)
            {
                bestInstantScore = combined;
                bestInstantLag = lag;
                bestInstantDeltaHops = phat >= onsetScore ? deltaHops : 0f;
            }

            float alpha = combined > _lagCoherenceScore[lag] ? 0.32f : 0.06f;
            _lagCoherenceScore[lag] += alpha * (combined - _lagCoherenceScore[lag]);
            sumSmoothScore += _lagCoherenceScore[lag];

            if (_lagCoherenceScore[lag] > bestSmoothScore)
            {
                bestSmoothScore = _lagCoherenceScore[lag];
                bestSmoothLag = lag;
            }
        }

        float meanSmooth = sumSmoothScore / (MaxLagHops + 1);
        int candidateLag = -1;

        if (bestSmoothScore > 0.17f && bestSmoothScore > meanSmooth * 1.60f)
        {
            candidateLag = bestSmoothLag;
        }
        else if (bestInstantScore > 0.32f)
        {
            candidateLag = Math.Clamp((int)MathF.Round(bestInstantLag + bestInstantDeltaHops), 0, MaxLagHops);
        }

        if (candidateLag >= 0)
        {
            int desiredAnchor = Math.Clamp(candidateLag - 1, 0, MaxLagHops);
            if (Math.Abs(desiredAnchor - _anchorLagHops) >= 2)
            {
                if (Math.Abs(desiredAnchor - _pendingBestLag) <= 1)
                {
                    _pendingLagStreak++;
                    if (_pendingLagStreak >= 2 || bestInstantScore > 0.40f)
                    {
                        ShiftPartitionWeights(desiredAnchor - _anchorLagHops);
                        _anchorLagHops = desiredAnchor;
                        _pendingLagStreak = 0;
                    }
                }
                else
                {
                    _pendingBestLag = desiredAnchor;
                    _pendingLagStreak = 1;
                    if (bestInstantScore > 0.46f)
                    {
                        ShiftPartitionWeights(desiredAnchor - _anchorLagHops);
                        _anchorLagHops = desiredAnchor;
                        _pendingLagStreak = 0;
                    }
                }
            }
        }
    }

    private void ShiftPartitionWeights(int deltaAnchor)
    {
        if (deltaAnchor == 0)
            return;

        if (Math.Abs(deltaAnchor) >= NumPartitions)
        {
            Array.Clear(_wRe);
            Array.Clear(_wIm);
            return;
        }

        if (deltaAnchor > 0)
        {
            int copyPartitions = NumPartitions - deltaAnchor;
            Array.Copy(_wRe, deltaAnchor * NumBins, _wRe, 0, copyPartitions * NumBins);
            Array.Copy(_wIm, deltaAnchor * NumBins, _wIm, 0, copyPartitions * NumBins);
            Array.Clear(_wRe, copyPartitions * NumBins, deltaAnchor * NumBins);
            Array.Clear(_wIm, copyPartitions * NumBins, deltaAnchor * NumBins);
        }
        else
        {
            int shift = -deltaAnchor;
            int copyPartitions = NumPartitions - shift;
            Array.Copy(_wRe, 0, _wRe, shift * NumBins, copyPartitions * NumBins);
            Array.Copy(_wIm, 0, _wIm, shift * NumBins, copyPartitions * NumBins);
            Array.Clear(_wRe, 0, shift * NumBins);
            Array.Clear(_wIm, 0, shift * NumBins);
        }
    }

    private void SynthesizeOverlapAdd(Span<float> outHop)
    {
        _fftIm[0] = 0f;
        _fftIm[NumBins - 1] = 0f;
        for (int k = 1; k < NumBins - 1; k++)
        {
            _fftRe[FftSize - k] = _fftRe[k];
            _fftIm[FftSize - k] = -_fftIm[k];
        }

        Ifft512(_fftRe, _fftIm);

        for (int n = 0; n < HopSize; n++)
        {
            float sample = _synthOla[n] + _fftRe[n] * _window[n];
            outHop[n] = sample;
            _synthOla[n] = _fftRe[HopSize + n] * _window[HopSize + n];
        }
    }

    private void Fft512(float[] re, float[] im)
    {
        for (int i = 0; i < FftSize; i++)
        {
            int j = _bitRev[i];
            if (j > i)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (int len = 2; len <= FftSize; len <<= 1)
        {
            int half = len >> 1;
            int step = FftSize / len;
            for (int i = 0; i < FftSize; i += len)
            {
                int tw = 0;
                for (int j = 0; j < half; j++)
                {
                    float wr = _twiddleCos[tw];
                    float wi = _twiddleSin[tw];
                    tw += step;

                    int u = i + j;
                    int v = u + half;

                    float tr = wr * re[v] - wi * im[v];
                    float ti = wr * im[v] + wi * re[v];

                    re[v] = re[u] - tr;
                    im[v] = im[u] - ti;
                    re[u] += tr;
                    im[u] += ti;
                }
            }
        }
    }

    private void Ifft512(float[] re, float[] im)
    {
        for (int i = 0; i < FftSize; i++)
            im[i] = -im[i];

        Fft512(re, im);

        const float invN = 1f / FftSize;
        for (int i = 0; i < FftSize; i++)
        {
            re[i] *= invN;
            im[i] = -im[i] * invN;
        }
    }
}
