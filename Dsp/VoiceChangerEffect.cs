namespace SoloVoice.Dsp;

public enum VoiceChangerPreset
{
    None = 0,
    DeepToughGuy = 1,   // Грубый взрослый мужик / Брутальный бас
    DemonBoss = 2,      // Демон / Повелитель тьмы
    Chipmunk = 3,       // Бурундук / Гелий
    CyborgRobot = 4,    // Киборг / Робот
    SwatRadio = 5,      // Рация / Спецназ
    Megaphone = 6,      // Мегафон / Рупор
    CaveGiant = 7,      // Великан в пещере
    AlienUfo = 8,       // Пришелец / НЛО
    Custom = 9
}

/// <summary>
/// Real-time zero-allocation Dual-Grain Hann Pitch Shifter + Sub-Bass Resonator + Radio/Megaphone Biquads
/// + Ring Modulator + Soft Overdrive + Spatial Delay/Echo at 48 kHz.
/// Runs AFTER Voice Isolation so speaker verification always sees the user's true voice!
/// </summary>
public sealed class VoiceChangerEffect
{
    private const int SampleRate = 48000;
    private const int PitchBufSize = 4096;
    private const int PitchBufMask = PitchBufSize - 1;
    private const float GrainSamples = 1440f; // 30 ms dual-Hann crossfade window (ideal for vocal pitch shifting)

    private readonly float[] _pitchRing = new float[PitchBufSize];
    private int _pitchWrite;
    private double _phasor;

    // Secondary sub-octave shifter for Demon / Giant depth
    private double _subPhasor;

    // Low-shelf / chest resonance biquad (~135 Hz)
    private float _lsX1, _lsX2, _lsY1, _lsY2;
    // Bandpass / radio filter state
    private float _bpLowState, _bpHighState;

    // Ring modulator & LFO vibrato phase
    private double _modPhase;
    private double _lfoPhase;

    // Echo / Cave delay buffer (up to 350 ms = 16800 samples)
    private readonly float[] _echoBuf = new float[19200];
    private int _echoWrite;

    // Simple PRNG for subtle walkie-talkie static hiss when speaking
    private uint _rngState = 0x12345678u;

    public void Reset()
    {
        Array.Clear(_pitchRing, 0, _pitchRing.Length);
        Array.Clear(_echoBuf, 0, _echoBuf.Length);
        _lsX1 = _lsX2 = _lsY1 = _lsY2 = 0f;
        _bpLowState = _bpHighState = 0f;
    }

    public void ProcessSampleBlock(Span<float> samples, FilterSettings settings)
    {
        if (!settings.VoiceChangerEnabled)
            return;

        var preset = settings.VoicePreset;
        float semitones = settings.VcPitchSemitones;
        float bassAmount = settings.VcBassBoost;      // 0..1
        float driveRobot = settings.VcRobotDrive;     // 0..1
        float echoAmount = settings.VcEchoSpace;      // 0..1

        if (preset == VoiceChangerPreset.None &&
            MathF.Abs(semitones) < 0.05f &&
            bassAmount < 0.02f &&
            driveRobot < 0.02f &&
            echoAmount < 0.02f)
        {
            return;
        }

        // Precompute peaking chest-bass biquad at 135 Hz (for DeepToughGuy / Giant / Custom bass)
        float b0 = 1f, b1 = 0f, b2 = 0f, a1 = 0f, a2 = 0f;
        if (bassAmount > 0.01f)
        {
            double gainDb = bassAmount * 10.5; // up to +10.5 dB warm chest resonance
            double A = Math.Pow(10.0, gainDb / 40.0);
            double w0 = 2.0 * Math.PI * 135.0 / SampleRate;
            double cosW = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * 0.85);

            double a0 = 1.0 + alpha / A;
            b0 = (float)((1.0 + alpha * A) / a0);
            b1 = (float)((-2.0 * cosW) / a0);
            b2 = (float)((1.0 - alpha * A) / a0);
            a1 = (float)((2.0 * cosW) / a0);
            a2 = (float)(-(1.0 - alpha / A) / a0);
        }

        double pitchRatio = Math.Pow(2.0, semitones / 12.0);
        double phasorStep = (1.0 - pitchRatio) / GrainSamples;
        double subStep = (1.0 - 0.5) / GrainSamples; // -1 octave sub-layer

        bool isRadio = preset == VoiceChangerPreset.SwatRadio;
        bool isMegaphone = preset == VoiceChangerPreset.Megaphone;
        bool isRobot = preset == VoiceChangerPreset.CyborgRobot;
        bool isAlien = preset == VoiceChangerPreset.AlienUfo;
        bool isDemon = preset == VoiceChangerPreset.DemonBoss;
        bool isToughGuy = preset == VoiceChangerPreset.DeepToughGuy;

        int echoDelaySamples = preset switch
        {
            VoiceChangerPreset.CyborgRobot => 580,   // ~12 ms metallic comb resonance
            VoiceChangerPreset.Megaphone => 3600,    // ~75 ms stadium slapback
            VoiceChangerPreset.DemonBoss => 6800,    // ~141 ms dark underworld echo
            VoiceChangerPreset.CaveGiant => 8400,    // ~175 ms cavern echo
            VoiceChangerPreset.AlienUfo => 4800,     // ~100 ms sci-fi delay
            _ => 5600                                // ~116 ms spatial echo
        };

        for (int i = 0; i < samples.Length; i++)
        {
            float dry = samples[i];

            // Write to pitch circular buffer
            _pitchRing[_pitchWrite] = dry;

            float s;
            if (Math.Abs(semitones) > 0.05f || isAlien)
            {
                double curStep = phasorStep;
                if (isAlien)
                {
                    // Sci-Fi vibrato LFO (6.5 Hz pitch wobble)
                    _lfoPhase += 6.5 / SampleRate;
                    if (_lfoPhase >= 1.0) _lfoPhase -= 1.0;
                    double lfoRatio = Math.Pow(2.0, (semitones + 2.2 * Math.Sin(2.0 * Math.PI * _lfoPhase)) / 12.0);
                    curStep = (1.0 - lfoRatio) / GrainSamples;
                }

                _phasor += curStep;
                if (_phasor >= 1.0) _phasor -= 1.0;
                else if (_phasor < 0.0) _phasor += 1.0;

                double phasorB = _phasor + 0.5;
                if (phasorB >= 1.0) phasorB -= 1.0;

                float sampleA = ReadFractional(_pitchWrite, (float)(_phasor * GrainSamples));
                float sampleB = ReadFractional(_pitchWrite, (float)(phasorB * GrainSamples));

                float winA = 0.5f - 0.5f * MathF.Cos((float)(2.0 * Math.PI * _phasor));
                float winB = 1.0f - winA;

                s = sampleA * winA + sampleB * winB;

                // For "Грубый взрослый мужик": blend 18% crisp high-passed dry consonants so speech stays 100% natural & articulate!
                if (isToughGuy)
                {
                    s = s * 0.88f + dry * 0.14f;
                }
            }
            else
            {
                s = dry;
            }

            // Sub-octave monster layer for Demon
            if (isDemon)
            {
                _subPhasor += subStep;
                if (_subPhasor >= 1.0) _subPhasor -= 1.0;
                double subB = _subPhasor + 0.5;
                if (subB >= 1.0) subB -= 1.0;

                float subA = ReadFractional(_pitchWrite, (float)(_subPhasor * GrainSamples));
                float subSampleB = ReadFractional(_pitchWrite, (float)(subB * GrainSamples));
                float wA = 0.5f - 0.5f * MathF.Cos((float)(2.0 * Math.PI * _subPhasor));
                float sub = subA * wA + subSampleB * (1.0f - wA);
                s = s * 0.78f + sub * 0.38f;
            }

            _pitchWrite = (_pitchWrite + 1) & PitchBufMask;

            // Chest Bass Resonance EQ
            if (bassAmount > 0.01f)
            {
                float eq = b0 * s + b1 * _lsX1 + b2 * _lsX2 + a1 * _lsY1 + a2 * _lsY2;
                _lsX2 = _lsX1;
                _lsX1 = s;
                _lsY2 = _lsY1;
                _lsY1 = eq;
                s = eq;
            }

            // Robot / Alien Ring Modulation or Tough/Radio/Megaphone Drive
            if (isRobot || isAlien)
            {
                double modFreq = isRobot ? 58.0 : 115.0;
                _modPhase += modFreq / SampleRate;
                if (_modPhase >= 1.0) _modPhase -= 1.0;
                float carrier = MathF.Sin((float)(2.0 * Math.PI * _modPhase));
                float depth = Math.Clamp(0.45f + 0.55f * driveRobot, 0f, 1f);
                s = s * (1.0f - depth) + (s * carrier * 1.35f) * depth;
            }
            else if (isRadio || isMegaphone)
            {
                // Narrowband radio / horn filter (400 Hz .. 2800 Hz) + crunchy communication overdrive
                _bpLowState += 0.28f * (s - _bpLowState);   // Low-pass ~2.7 kHz
                _bpHighState += 0.055f * (_bpLowState - _bpHighState); // High-pass ~420 Hz
                float band = _bpLowState - _bpHighState;

                float driveGain = 2.2f + 4.5f * driveRobot;
                s = MathF.Tanh(band * driveGain) * 0.78f;

                // Subtle authentic walkie-talkie static when voice is active
                if (isRadio && MathF.Abs(dry) > 0.008f)
                {
                    _rngState = _rngState * 1664525u + 1013904223u;
                    float white = ((_rngState >> 9) * (1.0f / 8388608.0f)) - 1.0f;
                    s += white * 0.012f * driveRobot;
                }
            }
            else if (driveRobot > 0.03f)
            {
                // Warm vocal saturation / grit (adds masculine rasp on DeepToughGuy or growl on Demon)
                float drive = 1.0f + driveRobot * 2.8f;
                s = MathF.Tanh(s * drive) / MathF.Tanh(drive);
            }

            // Spatial Echo / Metallic Comb
            if (echoAmount > 0.02f)
            {
                int readIdx = _echoWrite - echoDelaySamples;
                if (readIdx < 0) readIdx += _echoBuf.Length;
                float delayed = _echoBuf[readIdx];
                float feedback = isRobot ? 0.52f : (0.28f + 0.25f * echoAmount);
                _echoBuf[_echoWrite] = Math.Clamp(s + delayed * feedback, -1.5f, 1.5f);
                _echoWrite++;
                if (_echoWrite >= _echoBuf.Length) _echoWrite = 0;

                s = s + delayed * (0.48f * echoAmount);
            }

            samples[i] = s;
        }
    }

    private float ReadFractional(int writePos, float delaySamples)
    {
        float readPos = writePos - delaySamples - 2f;
        while (readPos < 0f) readPos += PitchBufSize;
        int idx0 = ((int)readPos) & PitchBufMask;
        int idx1 = (idx0 + 1) & PitchBufMask;
        float frac = readPos - (int)readPos;
        return _pitchRing[idx0] + (_pitchRing[idx1] - _pitchRing[idx0]) * frac;
    }
}
