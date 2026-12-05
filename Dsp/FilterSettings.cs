namespace SoloVoice.Dsp;

public enum FilterPreset
{
    MaxIsolation = 0,   // Макс. выделение моего голоса (сосед громкий)
    Balanced = 1,       // Естественный баланс
    SoftStudio = 2,     // Мягкий студийный (тихая комната)
    Custom = 3
}

public sealed class FilterSettings
{
    public bool FilterEnabled { get; set; } = true;
    public string Language { get; set; } = ""; // "ru" or "en" (auto-detected from OS if empty)
    public FilterPreset ActivePreset { get; set; } = FilterPreset.MaxIsolation;

    /// <summary>0..1: Strength of VoxLock TSE-BSRNN neural target-speaker voice extraction.</summary>
    public float NeuralVoiceIsolation { get; set; } = 0.98f;

    /// <summary>0..1: Strength of RNNoise neural non-speech noise suppression (fans, keyboard, hiss).</summary>
    public bool AiRnNoiseEnabled { get; set; } = true;
    public float AiRnNoiseStrength { get; set; } = 0.85f;

    /// <summary>0..1: Smooth broadcast AGC + gentle optical compression so quiet & loud phrases sound steady.</summary>
    public float VoiceSmoothingAgc { get; set; } = 0.72f;

    /// <summary>Studio presence clarity + subtle warmth + de-esser for dynamic mics (Fifine AM8).</summary>
    public bool StudioTonePolish { get; set; } = true;

    /// <summary>Gentle silence floor attenuation when nobody is talking (0..1, soft expander, NEVER chops speech).</summary>
    public float SilenceCleanup { get; set; } = 0.50f;

    /// <summary>Makeup output gain in dB (-12 .. +15 dB).</summary>
    public float OutputGainDb { get; set; } = 1.5f;

    public string? PreferredInputDeviceId { get; set; }
    public string? PreferredOutputDeviceId { get; set; }
    public string? LastRealMicDeviceId { get; set; }
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool AutoSwitchWindowsMic { get; set; } = true;
    public bool HasCompletedSetupGuide { get; set; } = false;

    // --- Fun Voice Changer Settings ---
    public bool VoiceChangerEnabled { get; set; } = false;
    public VoiceChangerPreset VoicePreset { get; set; } = VoiceChangerPreset.DeepToughGuy;
    public float VcPitchSemitones { get; set; } = -3.6f;
    public float VcBassBoost { get; set; } = 0.68f;
    public float VcRobotDrive { get; set; } = 0.22f;
    public float VcEchoSpace { get; set; } = 0.0f;

    public void ApplyPreset(FilterPreset preset)
    {
        ActivePreset = preset;
        switch (preset)
        {
            case FilterPreset.MaxIsolation:
                NeuralVoiceIsolation = 1.00f;
                AiRnNoiseEnabled = true;
                AiRnNoiseStrength = 0.90f;
                VoiceSmoothingAgc = 0.75f;
                SilenceCleanup = 0.65f;
                StudioTonePolish = true;
                break;

            case FilterPreset.Balanced:
                NeuralVoiceIsolation = 0.92f;
                AiRnNoiseEnabled = true;
                AiRnNoiseStrength = 0.78f;
                VoiceSmoothingAgc = 0.68f;
                SilenceCleanup = 0.40f;
                StudioTonePolish = true;
                break;

            case FilterPreset.SoftStudio:
                NeuralVoiceIsolation = 0.80f;
                AiRnNoiseEnabled = true;
                AiRnNoiseStrength = 0.65f;
                VoiceSmoothingAgc = 0.60f;
                SilenceCleanup = 0.20f;
                StudioTonePolish = true;
                break;
        }
    }

    public void ApplyVoiceChangerPreset(VoiceChangerPreset preset)
    {
        VoicePreset = preset;
        switch (preset)
        {
            case VoiceChangerPreset.None:
                VcPitchSemitones = 0f; VcBassBoost = 0f; VcRobotDrive = 0f; VcEchoSpace = 0f;
                break;
            case VoiceChangerPreset.DeepToughGuy:
                VcPitchSemitones = -3.6f; VcBassBoost = 0.72f; VcRobotDrive = 0.24f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.DemonBoss:
                VcPitchSemitones = -6.8f; VcBassBoost = 0.85f; VcRobotDrive = 0.55f; VcEchoSpace = 0.45f;
                break;
            case VoiceChangerPreset.Chipmunk:
                VcPitchSemitones = +7.2f; VcBassBoost = 0.0f; VcRobotDrive = 0.05f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.CyborgRobot:
                VcPitchSemitones = -1.2f; VcBassBoost = 0.25f; VcRobotDrive = 0.78f; VcEchoSpace = 0.55f;
                break;
            case VoiceChangerPreset.SwatRadio:
                VcPitchSemitones = -0.5f; VcBassBoost = 0.0f; VcRobotDrive = 0.65f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.Megaphone:
                VcPitchSemitones = 0.0f; VcBassBoost = 0.0f; VcRobotDrive = 0.75f; VcEchoSpace = 0.35f;
                break;
            case VoiceChangerPreset.CaveGiant:
                VcPitchSemitones = -4.8f; VcBassBoost = 0.80f; VcRobotDrive = 0.15f; VcEchoSpace = 0.70f;
                break;
            case VoiceChangerPreset.AlienUfo:
                VcPitchSemitones = +2.5f; VcBassBoost = 0.0f; VcRobotDrive = 0.68f; VcEchoSpace = 0.50f;
                break;
        }
    }

    public FilterSettings Clone() => (FilterSettings)MemberwiseClone();
}
