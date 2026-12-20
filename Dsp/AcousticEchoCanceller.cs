namespace SoloVoice.Dsp;

/// <summary>
/// Real-time 48 kHz Acoustic Echo Canceller (AEC) and System-Audio Loopback Suppressor.
/// Combines:
///   1. Shift-invariant differential-phase GCC-PHAT bulk delay estimation (0..245 ms speaker + room latency).
///   2. 16-partition (85.3 ms) Double-Talk-Safe Partitioned Block Frequency-Domain Adaptive Filter (PBFDAF).
///   3. 16-band ERB perceptual residual echo, reverb-tail, and speaker-harmonic nonlinear post-filter.
/// Eliminates all system audio, music, videos, games, and call voices playing from PC speakers while
/// leaving headphone users completely untouched (0 dB attenuation when zero speaker-to-mic coupling exists).
/// </summary>
public sealed class AcousticEchoCanceller
{
    public const int SampleRate = 48000;
    public const int FftSize = 512;
    public const int HopSize = 256; // 5.33 ms hop matching VoiceIsolationProcessor
    public const int NumBins = FftSize / 2 + 1; // 257 bins (93.75 Hz spacing)

    private const int HistoryFrames = 64; // 341.3 ms ring buffer (power of 2)
    private const int HistoryMask = HistoryFrames - 1;
    private const int NumPartitions = 16; // 85.3 ms active linear room impulse response filter
    private const int MaxLagHops = 45;    // 0..240 ms bulk delay search range (45 + 16 < 64)
    private const int NumBands = 16;

    // 16 perceptual ERB-like bin boundaries covering 0..24 kHz (indices into 0..257)
    private static readonly int[] BandEdges =
    [
        1, 3, 5, 8, 11, 15, 20, 26, 34, 44, 57, 74, 96, 126, 166, 212, NumBins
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
    private readonly float[] _gccRe = new float[FftSize];
    private readonly float[] _gccIm = new float[FftSize];
    private readonly float[] _micRe = new float[NumBins];
    private readonly float[] _micIm = new float[NumBins];
    private readonly float[] _errRe = new float[NumBins];
    private readonly float[] _errIm = new float[NumBins];
    private readonly float[] _estRe = new float[NumBins];
    private readonly float[] _estIm = new float[NumBins];

    // Circular history of far-end speaker STFT spectra [HistoryFrames * NumBins]
    private readonly float[] _refSpecRe = new float[HistoryFrames * NumBins];
    private readonly float[] _refSpecIm = new float[HistoryFrames * NumBins];
    private readonly float[] _refFramePower = new float[HistoryFrames];
    private int _histHead;

    // Partitioned frequency-domain adaptive filter weights [NumPartitions * NumBins]
    private readonly float[] _wRe = new float[NumPartitions * NumBins];
    private readonly float[] _wIm = new float[NumPartitions * NumBins];

    // Delay estimator state
    private readonly float[] _lagCoherenceScore = new float[MaxLagHops + 1];
    private readonly float[] _unitMicRe = new float[180];
    private readonly float[] _unitMicIm = new float[180];
    private int _anchorLagHops = 2;
    private int _pendingBestLag = 2;
    private int _pendingLagStreak;

    // Per-bin smoothed power & cross-coherence state
    private readonly float[] _smoothMicPow = new float[NumBins];
    private readonly float[] _smoothErrPow = new float[NumBins];
    private readonly float[] _smoothGain = new float[NumBins];

    // Per-band acoustic coupling, linear misadjustment ratio, reverb tail, and coherence state
    private readonly float[] _bandCouplingGain = new float[NumBands];
    private readonly float[] _bandLinearMisadj = new float[NumBands];
    private readonly float[] _bandReverbPsd = new float[NumBands];
    private readonly float[] _bandCrossRe = new float[NumBands];
    private readonly float[] _bandCrossIm = new float[NumBands];
    private readonly float[] _bandMicPsd = new float[NumBands];
    private readonly float[] _bandRefPsd = new float[NumBands];
    private readonly float[] _bandTargetGain = new float[NumBands];

    private float _speakerCouplingConfidence;
    private float _smoothedDoubleTalkProb;
    private int _farEndSilentHops = 1000;
    private float _lastEchoReductionDb;

    public float SpeakerCouplingConfidence => _speakerCouplingConfidence;
    public int EstimatedDelayMs => (int)MathF.Round((_anchorLagHops + 1) * (HopSize * 1000f / SampleRate));
    public float LastEchoReductionDb => _lastEchoReductionDb;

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

        int bits = 9; // log2(512)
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
        Array.Fill(_bandLinearMisadj, 1.0f);
    }

    public void Reset()
    {
        Array.Clear(_micInHist);
        Array.Clear(_refInHist);
        Array.Clear(_synthOla);
        Array.Clear(_refSpecRe);
        Array.Clear(_refSpecIm);
        Array.Clear(_refFramePower);
        Array.Clear(_wRe);
        Array.Clear(_wIm);
        Array.Clear(_lagCoherenceScore);
        Array.Clear(_smoothMicPow);
        Array.Clear(_smoothErrPow);
        Array.Clear(_bandCouplingGain);
        Array.Clear(_bandReverbPsd);
        Array.Clear(_bandCrossRe);
        Array.Clear(_bandCrossIm);
        Array.Clear(_bandMicPsd);
        Array.Clear(_bandRefPsd);
        Array.Fill(_smoothGain, 1.0f);
        Array.Fill(_bandTargetGain, 1.0f);
        Array.Fill(_bandLinearMisadj, 1.0f);
        _histHead = 0;
        _anchorLagHops = 2;
        _pendingBestLag = 2;
        _pendingLagStreak = 0;
        _speakerCouplingConfidence = 0f;
        _smoothedDoubleTalkProb = 0f;
        _farEndSilentHops = 1000;
        _lastEchoReductionDb = 0f;
    }

    /// <summary>
    /// Processes exactly one 256-sample (5.33 ms @ 48 kHz) hop of microphone and WASAPI loopback speaker reference.
    /// </summary>
    public void ProcessHop(
        ReadOnlySpan<float> micHop,
        ReadOnlySpan<float> speakerRefHop,
        Span<float> cleanOutHop,
        bool enabled,
        bool pauseAdaptation = false)
    {
        // Shift 512-sample sliding analysis windows by 256 samples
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

        int headOffset = _histHead * NumBins;
        float refBandEnergy = 0f;
        for (int k = 0; k < NumBins; k++)
        {
            float re = _fftRe[k];
            float im = _fftIm[k];
            _refSpecRe[headOffset + k] = re;
            _refSpecIm[headOffset + k] = im;
            if (k >= 2 && k <= 120)
                refBandEnergy += re * re + im * im;
        }
        _refFramePower[_histHead] = refBandEnergy;

        if (refHopEnergy > 1e-8f)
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

        bool aecActiveNow = enabled && !pauseAdaptation && _farEndSilentHops <= 72; // active through 384 ms room reverb tail
        if (!aecActiveNow)
        {
            // Seamless WOLA unity pass-through (zero phase jump when speakers start/stop playing!)
            for (int k = 0; k < NumBins; k++)
            {
                _smoothGain[k] = 0.85f * _smoothGain[k] + 0.15f;
                _fftRe[k] = _micRe[k];
                _fftIm[k] = _micIm[k];
            }
            _lastEchoReductionDb = 0f;
            SynthesizeOverlapAdd(cleanOutHop);
            _histHead = (_histHead + 1) & HistoryMask;
            return;
        }

        // 3. Shift-Invariant Differential-Phase GCC-PHAT Bulk Delay Search + Exact 512-pt IFFT Impulse Crest Verification
        var (instantBestPhat, impulseVerified, impulsePeak, impulseCrest) = UpdateBulkDelayEstimate(micHopEnergy);

        // Update physical speaker-to-mic coupling confidence BEFORE Stage A so closed headphones never adapt or cancel user vowels!
        float activeRefWindowPow = 0f;
        for (int m = 0; m < 8; m++)
        {
            activeRefWindowPow += _refFramePower[(_histHead - (_anchorLagHops + m)) & HistoryMask];
        }

        float totalMicBandPowPre = 0f;
        for (int k = 2; k <= 90; k++)
            totalMicBandPowPre += _micRe[k] * _micRe[k] + _micIm[k] * _micIm[k];

        if (activeRefWindowPow > 0.05f && totalMicBandPowPre < 1e-5f)
        {
            // Loud playback in headphones while mic is silent -> decay speaker coupling
            _speakerCouplingConfidence *= 0.90f;
            for (int b = 0; b < NumBands; b++)
                _bandCouplingGain[b] *= 0.93f;
        }
        else if (impulseVerified)
        {
            float strength = Math.Clamp((impulseCrest - 5.2f) / 4.5f, 0.25f, 1.0f);
            _speakerCouplingConfidence = Math.Clamp(
                _speakerCouplingConfidence + 0.42f * (strength - _speakerCouplingConfidence) + 0.22f * strength,
                0f, 1f);
        }
        else
        {
            _speakerCouplingConfidence *= 0.996f;
        }

        bool allowLinearStage = impulseVerified || _speakerCouplingConfidence >= 0.16f;

        // 4. Stage A: 16-Partition Double-Talk-Safe Complex NLMS Frequency-Domain Adaptive Filter
        float totalMicVoicePow = 0f;
        float totalErrVoicePow = 0f;
        float totalEstVoicePow = 0f;

        _errRe[0] = 0f; _errIm[0] = 0f;
        _estRe[0] = 0f; _estIm[0] = 0f;
        _errRe[NumBins - 1] = 0f; _errIm[NumBins - 1] = 0f;
        _estRe[NumBins - 1] = 0f; _estIm[NumBins - 1] = 0f;

        for (int k = 1; k < NumBins - 1; k++)
        {
            float dRe = _micRe[k];
            float dIm = _micIm[k];
            float dPow = dRe * dRe + dIm * dIm;

            if (!allowLinearStage)
            {
                _estRe[k] = 0f;
                _estIm[k] = 0f;
                _errRe[k] = dRe;
                _errIm[k] = dIm;
                if (k >= 2 && k <= 90)
                {
                    totalMicVoicePow += dPow;
                    totalErrVoicePow += dPow;
                }
                continue;
            }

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
            if (ePow > dPow * 1.45f && _smoothErrPow[k] > _smoothMicPow[k] * 1.12f)
            {
                eRe = dRe;
                eIm = dIm;
                ePow = dPow;
                yRe = 0f;
                yIm = 0f;
                for (int m = 0; m < NumPartitions; m++)
                {
                    int wIdx = m * NumBins + k;
                    _wRe[wIdx] *= 0.88f;
                    _wIm[wIdx] *= 0.88f;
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
                totalEstVoicePow += yRe * yRe + yIm * yIm;
            }

            // Valin/SpeexDSP double-talk-protected normalized step size:
            // placing 2.4 * ePow in the denominator automatically throttles adaptation when user speaks!
            if (xTotalPow > 1e-6f)
            {
                float mu = 0.34f / (xTotalPow + 2.4f * ePow + 1e-5f);
                for (int m = 0; m < NumPartitions; m++)
                {
                    int frameIdx = (_histHead - (_anchorLagHops + m)) & HistoryMask;
                    int xIdx = frameIdx * NumBins + k;
                    float xRe = _refSpecRe[xIdx];
                    float xIm = _refSpecIm[xIdx];

                    int wIdx = m * NumBins + k;
                    float leak = m < 4 ? 0.9999f : 0.9995f;
                    // W += mu * E * conj(X)
                    _wRe[wIdx] = _wRe[wIdx] * leak + mu * (eRe * xRe + eIm * xIm);
                    _wIm[wIdx] = _wIm[wIdx] * leak + mu * (eIm * xRe - eRe * xIm);
                }
            }
        }

        // 5. Stage B: Perceptual 16-Band Coupling Tracker, Double-Talk Detector & Residual Echo Suppressor
        int prevRefFrame = (_histHead - _anchorLagHops) & HistoryMask;
        int primaryRefFrame = (_histHead - (_anchorLagHops + 1)) & HistoryMask;
        int nextRefFrame = (_histHead - (_anchorLagHops + 2)) & HistoryMask;
        int tailRefFrame = (_histHead - (_anchorLagHops + 3)) & HistoryMask;

        if (!allowLinearStage)
        {
            // Verified zero speaker coupling (e.g. closed headphones): 100% transparent unity pass-through!
            for (int k = 0; k < NumBins; k++)
            {
                _smoothGain[k] = 0.85f * _smoothGain[k] + 0.15f;
                _fftRe[k] = _micRe[k];
                _fftIm[k] = _micIm[k];
            }
            _lastEchoReductionDb = 0f;
            SynthesizeOverlapAdd(cleanOutHop);
            _histHead = (_histHead + 1) & HistoryMask;
            return;
        }

        float effectiveImpulseStrength = impulseVerified
            ? Math.Clamp(Math.Max(instantBestPhat, impulsePeak * 1.4f), 0f, 1f)
            : 0f;

        Span<float> bandErrPow = stackalloc float[NumBands];
        Span<float> bandEchoPsd = stackalloc float[NumBands];
        Span<float> bandDirectEcho = stackalloc float[NumBands];

        float sumVoiceEchoPsd = 0f;
        float sumVoiceExcessNear = 0f;
        float maxBandCoherence = 0f;

        for (int b = 0; b < NumBands; b++)
        {
            int kStart = BandEdges[b];
            int kEnd = BandEdges[b + 1];

            float dBand = 0f;
            float eBand = 0f;
            float yBand = 0f;
            float xDirectBand = 0f;
            float xTailBand = 0f;
            float crossRe = 0f;
            float crossIm = 0f;

            for (int k = kStart; k < kEnd; k++)
            {
                float dRe = _micRe[k];
                float dIm = _micIm[k];
                dBand += dRe * dRe + dIm * dIm;
                eBand += _errRe[k] * _errRe[k] + _errIm[k] * _errIm[k];
                yBand += _estRe[k] * _estRe[k] + _estIm[k] * _estIm[k];

                int x1 = primaryRefFrame * NumBins + k;
                int x0 = prevRefFrame * NumBins + k;
                int x2 = nextRefFrame * NumBins + k;
                int xT = tailRefFrame * NumBins + k;

                float xr = _refSpecRe[x1];
                float xi = _refSpecIm[x1];
                float p1 = xr * xr + xi * xi;
                float p0 = _refSpecRe[x0] * _refSpecRe[x0] + _refSpecIm[x0] * _refSpecIm[x0];
                float p2 = _refSpecRe[x2] * _refSpecRe[x2] + _refSpecIm[x2] * _refSpecIm[x2];
                float pT = _refSpecRe[xT] * _refSpecRe[xT] + _refSpecIm[xT] * _refSpecIm[xT];

                xDirectBand += Math.Max(p1, Math.Max(0.75f * p0, 0.85f * p2));
                xTailBand += pT;

                crossRe += dRe * xr + dIm * xi;
                crossIm += dIm * xr - dRe * xi;
            }

            // Update smoothed cross-spectral coherence per band
            _bandCrossRe[b] = 0.78f * _bandCrossRe[b] + 0.22f * crossRe;
            _bandCrossIm[b] = 0.78f * _bandCrossIm[b] + 0.22f * crossIm;
            _bandMicPsd[b] = 0.78f * _bandMicPsd[b] + 0.22f * dBand;
            _bandRefPsd[b] = 0.78f * _bandRefPsd[b] + 0.22f * xDirectBand;

            float crossMagSq = _bandCrossRe[b] * _bandCrossRe[b] + _bandCrossIm[b] * _bandCrossIm[b];
            float coherence = crossMagSq / (_bandMicPsd[b] * _bandRefPsd[b] + 1e-7f);
            coherence = Math.Clamp(coherence, 0f, 1f);
            if (b >= 1 && b <= 11 && xDirectBand > 1e-5f)
                maxBandCoherence = Math.Max(maxBandCoherence, coherence);

            // Learn physical speaker-to-mic transfer gain G_b and Stage A linear residual ratio rho_b during single-talk
            if (xDirectBand > 1e-5f && ((impulseVerified && _smoothedDoubleTalkProb < 0.30f) || (_speakerCouplingConfidence > 0.45f && coherence > 0.45f && _smoothedDoubleTalkProb < 0.25f)))
            {
                float measuredGain = Math.Clamp(dBand / (xDirectBand + 1e-7f), 0f, 6.0f);
                float rate = measuredGain < _bandCouplingGain[b] ? 0.14f : 0.22f;
                _bandCouplingGain[b] += rate * (measuredGain - _bandCouplingGain[b]);

                if (dBand > 1e-6f)
                {
                    float instantMisadj = Math.Clamp(eBand / (dBand + 1e-7f), 0.05f, 1.0f);
                    _bandLinearMisadj[b] = 0.80f * _bandLinearMisadj[b] + 0.20f * instantMisadj;
                }
            }

            // Effective coupling uses both learned G_b and verified instantaneous impulse energy (catches the very 1st chime frame!)
            float effectiveCoupling = _bandCouplingGain[b] * _speakerCouplingConfidence;
            if (impulseVerified && effectiveImpulseStrength > 0.22f && xDirectBand > 1e-5f && _smoothedDoubleTalkProb < 0.30f)
            {
                float instantCoupled = Math.Clamp((dBand / (xDirectBand + 1e-7f)) * Math.Clamp((impulseCrest - 5.0f) / 4.0f, 0f, 1f), 0f, 6.0f);
                effectiveCoupling = Math.Max(effectiveCoupling, instantCoupled);
            }

            float coupledDirect = effectiveCoupling * xDirectBand;
            _bandReverbPsd[b] = 0.78f * _bandReverbPsd[b] + 0.22f * (effectiveCoupling * xTailBand * 0.25f);

            // True residual echo remaining AFTER Stage A linear subtraction:
            // Before Stage A converges, _bandLinearMisadj[b] == 1.0 (full coupledDirect);
            // Once Stage A cancels 85-92% linearly, _bandLinearMisadj[b] drops to ~0.08..0.15 so Double-Talk preserves user speech!
            float postLinearDirect = coupledDirect * _bandLinearMisadj[b];
            float nlHarmonic = b >= 2 ? 0.03f * bandDirectEcho[b - 1] + 0.015f * bandDirectEcho[b - 2] : 0f;

            bandDirectEcho[b] = coupledDirect;
            bandErrPow[b] = eBand;
            bandEchoPsd[b] = postLinearDirect + _bandReverbPsd[b] + nlHarmonic;

            if (b >= 1 && b <= 11) // 180 Hz .. 7000 Hz core speech range
            {
                sumVoiceEchoPsd += bandEchoPsd[b];
                sumVoiceExcessNear += Math.Max(0f, eBand - 1.55f * bandEchoPsd[b]);
            }
        }

        // Determine Double-Talk probability (User speaking simultaneously over speakers vs. pure speaker/system audio)
        float instantDtProb = 0f;
        if (_speakerCouplingConfidence > 0.16f || impulseVerified)
        {
            float nearToEchoRatio = sumVoiceExcessNear / (sumVoiceEchoPsd + 1e-6f);
            if (nearToEchoRatio > 0.75f)
            {
                instantDtProb = Math.Clamp((nearToEchoRatio - 0.75f) / 2.0f, 0f, 1f);
            }
        }
        else
        {
            instantDtProb = 1f;
        }

        float dtRate = instantDtProb > _smoothedDoubleTalkProb ? 0.65f : 0.14f;
        _smoothedDoubleTalkProb += dtRate * (instantDtProb - _smoothedDoubleTalkProb);

        // Compute perceptual band suppression gains
        // - Far-end only (pure speaker / system sounds): aggressive suppression down to -52 dB (0.0025f)
        // - Double-talk (user talking over speakers): gentle Wiener post-filter preserving user vocal formants
        float minFloor = 0.0025f + 0.32f * _smoothedDoubleTalkProb;
        float overSubtract = 3.6f - 2.55f * _smoothedDoubleTalkProb;

        for (int b = 0; b < NumBands; b++)
        {
            float echo = bandEchoPsd[b];
            float err = bandErrPow[b];

            if (echo <= 1e-9f || (_speakerCouplingConfidence < 0.16f && !impulseVerified))
            {
                _bandTargetGain[b] = 1.0f;
                continue;
            }

            float cleanEst = Math.Max(0f, err - overSubtract * echo);
            float xi = cleanEst / (echo + 1e-9f);
            float wiener = xi / (xi + 1.0f);
            _bandTargetGain[b] = Math.Clamp(wiener, minFloor, 1.0f);
        }

        // In pure speaker-only single-talk (user is silent while speakers play), enforce broadband coherence suppression
        // so stray high-frequency sibilants or percussive system chimes never poke through individual bins!
        if (_smoothedDoubleTalkProb < 0.20f && (_speakerCouplingConfidence > 0.22f || impulseVerified) && sumVoiceEchoPsd > 1e-6f)
        {
            float globalBroadbandFloor = Math.Clamp(0.0025f + 0.12f * _smoothedDoubleTalkProb, 0.0025f, 0.08f);
            float avgMidGain = 0f;
            for (int b = 2; b <= 9; b++)
                avgMidGain += _bandTargetGain[b];
            avgMidGain /= 8f;

            if (avgMidGain < 0.22f)
            {
                float cap = Math.Max(globalBroadbandFloor, avgMidGain * 0.65f);
                for (int b = 0; b < NumBands; b++)
                    _bandTargetGain[b] = Math.Min(_bandTargetGain[b], cap);
            }
        }

        // Smoothly interpolate 16 perceptual band gains across all 257 FFT bins and apply to linear error spectrum E(k)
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
                float rate = targetG < _smoothGain[k] ? 0.68f : 0.24f;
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
            ? Math.Clamp(10f * MathF.Log10((totalMicVoicePow + 1e-9f) / (postVoicePow + 1e-9f)), 0f, 60f)
            : 0f;

        // 6. Inverse 512-pt FFT + sqrt-Hann WOLA synthesis
        SynthesizeOverlapAdd(cleanOutHop);
        _histHead = (_histHead + 1) & HistoryMask;
    }

    private (float BestPhat, bool ImpulseVerified, float ImpulsePeak, float ImpulseCrest) UpdateBulkDelayEstimate(float micHopEnergy)
    {
        if (micHopEnergy < 1e-8f)
            return (0f, false, 0f, 0f);

        const int kMin = 3;   // ~280 Hz
        const int kMax = 172; // ~16.1 kHz
        const int searchMax = 112;
        const int numPairs = searchMax - kMin;

        // Compute dynamic magnitude floor so narrowband harmonic sidelobes don't masquerade as broadband correlation
        float maxMicMag = 0f;
        for (int k = kMin; k <= kMax; k++)
        {
            float mag = MathF.Sqrt(_micRe[k] * _micRe[k] + _micIm[k] * _micIm[k]);
            if (mag > maxMicMag) maxMicMag = mag;
        }
        if (maxMicMag < 1e-4f)
            return (0f, false, 0f, 0f);

        float micMagFloor = Math.Max(1e-4f, maxMicMag * 0.015f);
        float activeMicBins = 0f;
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
                if (k <= searchMax) activeMicBins += 1f;
            }
            else
            {
                _unitMicRe[k] = 0f;
                _unitMicIm[k] = 0f;
            }
        }

        if (activeMicBins < 14f)
            return (0f, false, 0f, 0f);

        float bestInstantPhat = 0f;
        int bestInstantLag = _anchorLagHops + 1;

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

            int baseIdx = frameIdx * NumBins;
            float prevUr = 0f;
            float prevUi = 0f;
            bool hasPrev = false;

            float diffSumRe = 0f;
            float diffSumIm = 0f;
            int validPairs = 0;

            for (int k = kMin; k <= searchMax; k++)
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

            float phat = 0f;
            if (validPairs >= 16)
            {
                float norm = MathF.Sqrt(diffSumRe * diffSumRe + diffSumIm * diffSumIm) / Math.Max(36, validPairs);
                phat = norm * Math.Clamp((float)validPairs / (numPairs * 0.55f), 0.25f, 1.0f);

                if (phat > bestInstantPhat)
                {
                    bestInstantPhat = phat;
                    bestInstantLag = lag;
                }
            }

            float alpha = phat > _lagCoherenceScore[lag] ? 0.30f : 0.06f;
            _lagCoherenceScore[lag] += alpha * (phat - _lagCoherenceScore[lag]);
            sumSmoothScore += _lagCoherenceScore[lag];

            if (_lagCoherenceScore[lag] > bestSmoothScore)
            {
                bestSmoothScore = _lagCoherenceScore[lag];
                bestSmoothLag = lag;
            }
        }

        // Exact 512-point IFFT GCC-PHAT Impulse Crest Verification on the top candidate lag:
        // A real physical speaker-to-mic acoustic path produces a sharp causal time-domain impulse peak
        // (Crest Factor = Peak / RMS >= 5.6 across 512 sample lags), whereas uncorrelated speech + headphone
        // audio has random phase across frequencies (Gaussian Crest Factor ~ 3.0..4.3).
        int probeLag = bestInstantPhat >= bestSmoothScore * 0.85f ? bestInstantLag : bestSmoothLag;
        var (impulseVerified, impulsePeak, impulseCrest, subSampleShift) = VerifyImpulseCouplingIfft(probeLag, kMin, kMax);

        // Also check current locked lag if probeLag was a noisy runner-up
        int currentPrimaryLag = Math.Clamp(_anchorLagHops + 1, 0, MaxLagHops);
        if (!impulseVerified && currentPrimaryLag != probeLag)
        {
            var curCheck = VerifyImpulseCouplingIfft(currentPrimaryLag, kMin, kMax);
            if (curCheck.Verified)
            {
                probeLag = currentPrimaryLag;
                impulseVerified = true;
                impulsePeak = curCheck.Peak;
                impulseCrest = curCheck.Crest;
                subSampleShift = curCheck.SubSampleOffset;
            }
        }

        if (impulseVerified)
        {
            int refinedLag = Math.Clamp((int)MathF.Round(probeLag + (float)subSampleShift / HopSize), 0, MaxLagHops);
            int desiredAnchor = Math.Clamp(refinedLag - 1, 0, MaxLagHops);
            if (Math.Abs(desiredAnchor - _anchorLagHops) >= 2)
            {
                if (Math.Abs(desiredAnchor - _pendingBestLag) <= 1)
                {
                    _pendingLagStreak++;
                    if (_pendingLagStreak >= 2 || impulseCrest > 7.5f)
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
                    if (impulseCrest > 8.0f && _speakerCouplingConfidence < 0.45f)
                    {
                        ShiftPartitionWeights(desiredAnchor - _anchorLagHops);
                        _anchorLagHops = desiredAnchor;
                        _pendingLagStreak = 0;
                    }
                }
            }
        }

        return (bestInstantPhat, impulseVerified, impulsePeak, impulseCrest);
    }

    private (bool Verified, float Peak, float Crest, int SubSampleOffset) VerifyImpulseCouplingIfft(int lag, int kMin, int kMax)
    {
        if (lag < 0 || lag > MaxLagHops)
            return (false, 0f, 0f, 0);

        int frameIdx = (_histHead - lag) & HistoryMask;
        if (_refFramePower[frameIdx] < 1e-4f)
            return (false, 0f, 0f, 0);

        Array.Clear(_gccRe);
        Array.Clear(_gccIm);

        int baseIdx = frameIdx * NumBins;
        int activeBins = 0;
        for (int k = kMin; k <= kMax; k++)
        {
            float mr = _unitMicRe[k];
            float mi = _unitMicIm[k];
            if (mr == 0f && mi == 0f)
                continue;

            float xr = _refSpecRe[baseIdx + k];
            float xi = _refSpecIm[baseIdx + k];
            float xMag = MathF.Sqrt(xr * xr + xi * xi);
            if (xMag < 1e-3f)
                continue;

            float invX = 1f / xMag;
            xr *= invX;
            xi *= invX;

            float cr = mr * xr + mi * xi;
            float ci = mi * xr - mr * xi;
            _gccRe[k] = cr;
            _gccIm[k] = ci;
            _gccRe[FftSize - k] = cr;
            _gccIm[FftSize - k] = -ci;
            activeBins++;
        }

        if (activeBins < 18)
            return (false, 0f, 0f, 0);

        Ifft512(_gccRe, _gccIm);

        float peak = 0f;
        double sumSq = 0.0;
        int peakIdx = 0;
        for (int n = 0; n < FftSize; n++)
        {
            float v = MathF.Abs(_gccRe[n]);
            sumSq += (double)v * v;
            if (v > peak)
            {
                peak = v;
                peakIdx = n;
            }
        }

        float rms = (float)Math.Sqrt(sumSq / FftSize);
        float crest = peak / (rms + 1e-7f);
        // Normalize peak relative to active spectral fraction so full-band and speech-band signals scale consistently
        float normPeak = peak * (FftSize / (2f * Math.Max(24, activeBins)));
        int signedOffset = peakIdx <= HopSize ? peakIdx : peakIdx - FftSize;
        bool verified = crest >= 5.65f && normPeak >= 0.13f;
        return (verified, normPeak, crest, signedOffset);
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

        // Old partition m corresponded to lag (oldAnchor + m).
        // New partition mNew corresponds to lag (newAnchor + mNew) = (oldAnchor + deltaAnchor + mNew),
        // so mNew = m - deltaAnchor!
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
        // Reconstruct Hermitian conjugate symmetry for bins 257..511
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
