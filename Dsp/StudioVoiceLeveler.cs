namespace SoloVoice.Dsp;

/// <summary>
/// Studio Broadcast Voice Leveler & Tone Polish at 48 kHz:
/// 1) Speech-Gated AGC (Automatic Gain Control): smoothly lifts quiet phrases and tames loud shouts to a steady -16.5 dBFS
///    while freezing gain during pauses so room silence is never boosted.
/// 2) Soft-Knee Optical Vocal Compressor (3.5:1): evens out syllable-to-syllable dynamics.
/// 3) Dynamic Sibilance De-Esser + Fifine AM8 Broadcast Presence EQ + True-Peak Limiter (-1.2 dBFS).
/// </summary>
public sealed class StudioVoiceLeveler
{
    private const int SampleRate = 48000;
    private const float TargetSpeechDb = -16.5f;

    // Speech-gated AGC state
    private float _speechEnvSq = 0.002f; // ~ -27 dBFS initial estimate
    private float _agcGainDb = 0f;

    // Fast syllable compressor envelope
    private float _compEnvDb = -60f;

    // High-frequency sibilance de-esser detector
    private float _deEssHpState;
    private float _deEssEnv;

    // Studio Presence & Warmth EQ biquad states (130 Hz warm body + 3800 Hz clarity shelf)
    private readonly float _bodyB0, _bodyB1, _bodyB2, _bodyA1, _bodyA2;
    private float _bx1, _bx2, _by1, _by2;

    private readonly float _airB0, _airB1, _airB2, _airA1, _airA2;
    private float _ax1, _ax2, _ay1, _ay2;

    public float CurrentAgcGainDb => _agcGainDb;

    public StudioVoiceLeveler()
    {
        // +1.0 dB natural warm chest body at 135 Hz
        (_bodyB0, _bodyB1, _bodyB2, _bodyA1, _bodyA2) = ComputePeakingEq(135.0, 0.85, 1.0);
        // +1.2 dB gentle upper-mid air at 4200 Hz (transparent clarity without plastic/nasal emphasis)
        (_airB0, _airB1, _airB2, _airA1, _airA2) = ComputePeakingEq(4200.0, 0.80, 1.2);
    }

    private static (float b0, float b1, float b2, float a1, float a2) ComputePeakingEq(double freqHz, double q, double gainDb)
    {
        double A = Math.Pow(10.0, gainDb / 40.0);
        double w0 = 2.0 * Math.PI * freqHz / SampleRate;
        double cosW = Math.Cos(w0);
        double alpha = Math.Sin(w0) / (2.0 * q);

        double a0 = 1.0 + alpha / A;
        return (
            (float)((1.0 + alpha * A) / a0),
            (float)((-2.0 * cosW) / a0),
            (float)((1.0 - alpha * A) / a0),
            (float)((2.0 * cosW) / a0),
            (float)(-(1.0 - alpha / A) / a0)
        );
    }

    public void ProcessHop(Span<float> samples, bool isUserSpeakingActively, float smoothingStrength, bool studioTonePolish)
    {
        if (samples.IsEmpty)
            return;

        // 1. Update Speech-Gated Slow/Medium AGC once per 5.33 ms hop
        if (smoothingStrength > 0.02f)
        {
            float sumSq = 0f;
            for (int i = 0; i < samples.Length; i++)
                sumSq += samples[i] * samples[i];
            float hopMeanSq = sumSq / samples.Length;
            float hopDb = 10f * MathF.Log10(hopMeanSq + 1e-10f);

            // Only adapt AGC when real voice energy (> -46 dBFS) is actively passing through the gate!
            if (isUserSpeakingActively && hopDb > -46f)
            {
                // Faster tracking if sudden loud shout, smoother tracking on normal speech
                float envAlpha = hopMeanSq > _speechEnvSq ? 0.14f : 0.045f;
                _speechEnvSq = (1.0f - envAlpha) * _speechEnvSq + envAlpha * hopMeanSq;

                float measuredSpeechDb = 10f * MathF.Log10(_speechEnvSq + 1e-10f);
                float desiredGainDb = TargetSpeechDb - measuredSpeechDb;

                // Scale allowable AGC range by user's Smoothing slider: up to [-12 dB .. +11.5 dB]
                float maxBoost = 11.5f * smoothingStrength;
                float maxCut = -12.5f * smoothingStrength;
                desiredGainDb = Math.Clamp(desiredGainDb, maxCut, maxBoost);

                // Pull down fast if too loud (~35 ms), lift gently if quiet (~180 ms)
                float gainRate = desiredGainDb < _agcGainDb ? 0.16f : 0.035f;
                _agcGainDb += (desiredGainDb - _agcGainDb) * gainRate;
            }
            else
            {
                // Gate closed / silence between phrases: freeze AGC (very slow drift toward 0 dB over ~10 sec)
                _agcGainDb *= 0.9985f;
            }
        }
        else
        {
            _agcGainDb = 0f;
        }

        float agcLinear = MathF.Pow(10f, _agcGainDb / 20f);

        // Gentle transparent optical compressor parameters (up to 2.4:1 — avoids over-squashed robotic dynamics)
        float compRatio = 1.0f + 1.4f * smoothingStrength;
        const float compThreshDb = -17.5f;
        float makeupDb = 1.3f * smoothingStrength;
        float makeupLinear = MathF.Pow(10f, makeupDb / 20f);

        for (int i = 0; i < samples.Length; i++)
        {
            float s = samples[i] * agcLinear;

            // 2. Studio Broadcast Tone Polish (Body + Clarity + Soft De-Esser)
            if (studioTonePolish)
            {
                float b = _bodyB0 * s + _bodyB1 * _bx1 + _bodyB2 * _bx2 + _bodyA1 * _by1 + _bodyA2 * _by2;
                _bx2 = _bx1; _bx1 = s;
                _by2 = _by1; _by1 = b;

                float a = _airB0 * b + _airB1 * _ax1 + _airB2 * _ax2 + _airA1 * _ay1 + _airA2 * _ay2;
                _ax2 = _ax1; _ax1 = b;
                _ay2 = _ay1; _ay1 = a;
                s = a;

                // Soft dynamic De-Esser on harsh >4.5 kHz sibilance
                float sib = s - _deEssHpState;
                _deEssHpState += 0.48f * sib;
                float absSib = MathF.Abs(sib);
                _deEssEnv = absSib > _deEssEnv
                    ? 0.85f * _deEssEnv + 0.15f * absSib
                    : 0.992f * _deEssEnv + 0.008f * absSib;

                if (_deEssEnv > 0.14f)
                {
                    float sibReduce = Math.Clamp(0.14f / _deEssEnv, 0.45f, 1.0f);
                    s -= sib * (1.0f - sibReduce) * 0.65f;
                }
            }

            // 3. Fast Syllable Optical Compressor + True-Peak Ceiling Limiter
            if (smoothingStrength > 0.02f)
            {
                float abs = MathF.Abs(s) + 1e-7f;
                float instDb = 20f * MathF.Log10(abs);

                // 4 ms attack, 85 ms release at 48 kHz
                float coeff = instDb > _compEnvDb ? 0.0052f : 0.00025f;
                _compEnvDb += (instDb - _compEnvDb) * coeff;

                float gainReduceDb = 0f;
                float over = _compEnvDb - compThreshDb;
                if (over > -3f)
                {
                    // 6 dB soft knee
                    float kneeOver = over < 3f
                        ? (over + 3f) * (over + 3f) / 12f
                        : over;
                    gainReduceDb = -kneeOver * (1.0f - 1.0f / compRatio);
                }

                float compGain = MathF.Pow(10f, gainReduceDb / 20f) * makeupLinear;
                s *= compGain;
            }

            // Smooth broadcast ceiling limiter at -1.1 dBFS (0.88)
            if (MathF.Abs(s) > 0.55f)
            {
                s = 0.88f * MathF.Tanh(s / 0.88f);
            }

            samples[i] = s;
        }
    }
}
