namespace SoloVoice.Dsp;

public enum VoiceChangerPreset
{
    None = 0,
    DeepToughGuy = 1,   // Низкий баритон
    RadioHost = 2,      // Радиоведущий / Студийный FM
    DemonBoss = 3,      // Повелитель тьмы
    Chipmunk = 4,       // Бурундук / Гелий
    HighAnime = 5,      // Высокий мягкий голос
    CyborgRobot = 6,    // Киборг-робот
    SwatRadio = 7,      // Рация спецназа
    VintagePhone = 8,   // Старый телефон
    Megaphone = 9,      // Мегафон / Рупор
    CaveGiant = 10,     // Великан в пещере
    AlienUfo = 11,      // Пришелец / НЛО
    GhostHorror = 12    // Призрак / Хоррор
}

/// <summary>
/// Real-time zero-allocation Dual-Grain Hann Pitch Shifter + Sub-Bass Resonator + Radio/Phone/Megaphone Biquads
/// + Ring Modulator + Soft Overdrive + Spatial Delay/Echo at 48 kHz.
/// All 12 presets are factory-tuned for instant one-click use.
/// </summary>
public sealed class VoiceChangerEffect
{
    private const int SampleRate = 48000;
    private const int PitchBufSize = 4096;
    private const int PitchBufMask = PitchBufSize - 1;
    private const float GrainSamples = 1440f; // 30 ms dual-Hann crossfade window

    private readonly float[] _pitchRing = new float[PitchBufSize];
    private int _pitchWrite;
    private double _phasor;
    private double _subPhasor;

    private float _lsX1, _lsX2, _lsY1, _lsY2;
    private float _airX1, _airX2, _airY1, _airY2;
    private float _bpLowState, _bpHighState;

    private double _modPhase;
    private double _lfoPhase;

    private readonly float[] _echoBuf = new float[19200];
    private int _echoWrite;

    private uint _rngState = 0x12345678u;

    public void Reset()
    {
        Array.Clear(_pitchRing, 0, _pitchRing.Length);
        Array.Clear(_echoBuf, 0, _echoBuf.Length);
        _lsX1 = _lsX2 = _lsY1 = _lsY2 = 0f;
        _airX1 = _airX2 = _airY1 = _airY2 = 0f;
        _bpLowState = _bpHighState = 0f;
    }

    public void ProcessSampleBlock(Span<float> samples, FilterSettings settings)
    {
        if (!settings.VoiceChangerEnabled || settings.VoicePreset == VoiceChangerPreset.None)
            return;

        var preset = settings.VoicePreset;
        float semitones = settings.VcPitchSemitones;
        float bassAmount = settings.VcBassBoost;
        float driveRobot = settings.VcRobotDrive;
        float echoAmount = settings.VcEchoSpace;

        // Peaking chest-bass biquad at 130 Hz
        float b0 = 1f, b1 = 0f, b2 = 0f, a1 = 0f, a2 = 0f;
        if (bassAmount > 0.01f)
        {
            double gainDb = bassAmount * 10.5;
            double A = Math.Pow(10.0, gainDb / 40.0);
            double w0 = 2.0 * Math.PI * 130.0 / SampleRate;
            double cosW = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * 0.85);
            double a0 = 1.0 + alpha / A;
            b0 = (float)((1.0 + alpha * A) / a0);
            b1 = (float)((-2.0 * cosW) / a0);
            b2 = (float)((1.0 - alpha * A) / a0);
            a1 = (float)((2.0 * cosW) / a0);
            a2 = (float)(-(1.0 - alpha / A) / a0);
        }

        // Presence air shelf at 4500 Hz for RadioHost & HighAnime
        bool addCrispPresence = preset == VoiceChangerPreset.RadioHost || preset == VoiceChangerPreset.HighAnime;
        float ab0 = 1f, ab1 = 0f, ab2 = 0f, aa1 = 0f, aa2 = 0f;
        if (addCrispPresence)
        {
            double gainDb = preset == VoiceChangerPreset.RadioHost ? 4.2 : 3.0;
            double A = Math.Pow(10.0, gainDb / 40.0);
            double w0 = 2.0 * Math.PI * 4500.0 / SampleRate;
            double cosW = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * 0.80);
            double a0 = 1.0 + alpha / A;
            ab0 = (float)((1.0 + alpha * A) / a0);
            ab1 = (float)((-2.0 * cosW) / a0);
            ab2 = (float)((1.0 - alpha * A) / a0);
            aa1 = (float)((2.0 * cosW) / a0);
            aa2 = (float)(-(1.0 - alpha / A) / a0);
        }

        double pitchRatio = Math.Pow(2.0, semitones / 12.0);
        double phasorStep = (1.0 - pitchRatio) / GrainSamples;
        double subStep = (1.0 - 0.5) / GrainSamples;

        bool isRadio = preset == VoiceChangerPreset.SwatRadio;
        bool isPhone = preset == VoiceChangerPreset.VintagePhone;
        bool isMegaphone = preset == VoiceChangerPreset.Megaphone;
        bool isRobot = preset == VoiceChangerPreset.CyborgRobot;
        bool isAlien = preset == VoiceChangerPreset.AlienUfo;
        bool isGhost = preset == VoiceChangerPreset.GhostHorror;
        bool isDemon = preset == VoiceChangerPreset.DemonBoss;
        bool isToughOrRadioHost = preset == VoiceChangerPreset.DeepToughGuy || preset == VoiceChangerPreset.RadioHost;

        int echoDelaySamples = preset switch
        {
            VoiceChangerPreset.CyborgRobot => 580,   // ~12 ms metallic comb resonance
            VoiceChangerPreset.Megaphone => 3600,    // ~75 ms stadium slapback
            VoiceChangerPreset.DemonBoss => 6800,    // ~141 ms dark underworld echo
            VoiceChangerPreset.CaveGiant => 8400,    // ~175 ms cavern echo
            VoiceChangerPreset.AlienUfo => 4800,     // ~100 ms sci-fi delay
            VoiceChangerPreset.GhostHorror => 10200, // ~212 ms haunting spectral echo
            _ => 5600
        };

        for (int i = 0; i < samples.Length; i++)
        {
            float dry = samples[i];
            _pitchRing[_pitchWrite] = dry;

            float s;
            if (Math.Abs(semitones) > 0.05f || isAlien || isGhost)
            {
                double curStep = phasorStep;
                if (isAlien || isGhost)
                {
                    double rateHz = isAlien ? 6.5 : 3.2;
                    double depthSt = isAlien ? 2.2 : 0.65;
                    _lfoPhase += rateHz / SampleRate;
                    if (_lfoPhase >= 1.0) _lfoPhase -= 1.0;
                    double lfoRatio = Math.Pow(2.0, (semitones + depthSt * Math.Sin(2.0 * Math.PI * _lfoPhase)) / 12.0);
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

                if (isToughOrRadioHost)
                {
                    s = s * 0.88f + dry * 0.14f;
                }
            }
            else
            {
                s = dry;
            }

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

            if (bassAmount > 0.01f)
            {
                float eq = b0 * s + b1 * _lsX1 + b2 * _lsX2 + a1 * _lsY1 + a2 * _lsY2;
                _lsX2 = _lsX1; _lsX1 = s;
                _lsY2 = _lsY1; _lsY1 = eq;
                s = eq;
            }

            if (addCrispPresence)
            {
                float eqA = ab0 * s + ab1 * _airX1 + ab2 * _airX2 + aa1 * _airY1 + aa2 * _airY2;
                _airX2 = _airX1; _airX1 = s;
                _airY2 = _airY1; _airY1 = eqA;
                s = eqA;
            }

            if (isRobot || isAlien)
            {
                double modFreq = isRobot ? 58.0 : 115.0;
                _modPhase += modFreq / SampleRate;
                if (_modPhase >= 1.0) _modPhase -= 1.0;
                float carrier = MathF.Sin((float)(2.0 * Math.PI * _modPhase));
                float depth = Math.Clamp(0.45f + 0.55f * driveRobot, 0f, 1f);
                s = s * (1.0f - depth) + (s * carrier * 1.35f) * depth;
            }
            else if (isRadio || isMegaphone || isPhone)
            {
                float lpCoeff = isPhone ? 0.21f : 0.28f; // Phone ~2.1 kHz, Radio ~2.7 kHz
                float hpCoeff = isPhone ? 0.072f : 0.055f; // Phone ~550 Hz, Radio ~420 Hz
                _bpLowState += lpCoeff * (s - _bpLowState);
                _bpHighState += hpCoeff * (_bpLowState - _bpHighState);
                float band = _bpLowState - _bpHighState;

                float driveGain = isPhone ? 2.4f : (2.2f + 4.5f * driveRobot);
                s = MathF.Tanh(band * driveGain) * (isPhone ? 0.85f : 0.78f);

                if (isRadio && MathF.Abs(dry) > 0.008f)
                {
                    _rngState = _rngState * 1664525u + 1013904223u;
                    float white = ((_rngState >> 9) * (1.0f / 8388608.0f)) - 1.0f;
                    s += white * 0.012f * driveRobot;
                }
            }
            else if (driveRobot > 0.03f)
            {
                float drive = 1.0f + driveRobot * 2.8f;
                s = MathF.Tanh(s * drive) / MathF.Tanh(drive);
            }

            if (echoAmount > 0.02f)
            {
                int readIdx = _echoWrite - echoDelaySamples;
                if (readIdx < 0) readIdx += _echoBuf.Length;
                float delayed = _echoBuf[readIdx];
                float feedback = isRobot ? 0.52f : (isGhost ? 0.58f : (0.28f + 0.25f * echoAmount));
                _echoBuf[_echoWrite] = Math.Clamp(s + delayed * feedback, -1.5f, 1.5f);
                _echoWrite++;
                if (_echoWrite >= _echoBuf.Length) _echoWrite = 0;

                float mix = isGhost ? 0.60f : (0.48f * echoAmount);
                s = s * (isGhost ? 0.82f : 1.0f) + delayed * mix;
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
