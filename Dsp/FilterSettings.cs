namespace SoloVoice.Dsp;

public enum FilterPreset
{
    MaxIsolation = 0,
    Balanced = 1,
    SoftStudio = 2,
    Custom = 3
}

public enum MicrophoneType
{
    Condenser = 0,     // Настольный конденсаторный USB/XLR
    Dynamic = 1,       // Динамический вещательный
    Headset = 2,       // Гарнитура (наушники) / Петличка
    LaptopWebcam = 3   // Встроенный микрофон ноутбука / Веб-камеры
}

public sealed class FilterSettings
{
    public bool FilterEnabled { get; set; } = true;
    public string Language { get; set; } = "";
    public FilterPreset ActivePreset { get; set; } = FilterPreset.Balanced;
    public MicrophoneType MicType { get; set; } = MicrophoneType.Condenser;

    /// <summary>0..1: Strength of VoxLock TSE-BSRNN neural target-speaker voice extraction.</summary>
    public float NeuralVoiceIsolation { get; set; } = 0.84f;

    /// <summary>Secondary RNNoise neural filter — enabled ONLY in Maximum Isolation mode (exact v1.0.0 behavior).</summary>
    public bool AiRnNoiseEnabled { get; set; } = false;
    public float AiRnNoiseStrength { get; set; } = 0.0f;
    public bool UseHardMaxMask { get; set; } = false;

    /// <summary>0..1: Smooth broadcast AGC + gentle optical compression so quiet & loud phrases sound steady.</summary>
    public float VoiceSmoothingAgc { get; set; } = 0.58f;

    /// <summary>Studio presence clarity + subtle warmth + de-esser.</summary>
    public bool StudioTonePolish { get; set; } = true;

    /// <summary>Gentle silence floor attenuation when nobody is talking (0..1, soft expander, NEVER chops speech).</summary>
    public float SilenceCleanup { get; set; } = 0.35f;

    /// <summary>Makeup output gain in dB (-10 .. +15 dB).</summary>
    public float OutputGainDb { get; set; } = 1.5f;

    public string? PreferredInputDeviceId { get; set; }
    public string? PreferredOutputDeviceId { get; set; }
    public string? LastRealMicDeviceId { get; set; }
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool AutoSwitchWindowsMic { get; set; } = true;
    public bool SuppressSystemSpeakerAudio { get; set; } = true;
    public bool AutoUpdateEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public bool HasCompletedSetupGuide { get; set; } = false;

    // --- Optional Direct Voicemeeter Remote Audio Callback SDK Integration ---
    public bool UseVoicemeeterSdk { get; set; } = false;
    public int VoicemeeterStripNumber { get; set; } = 1; // 1..5 (Hardware Input Strip #1..#5)

    // --- Global Hotkeys & On-Screen HUD Overlay ---
    public string HotkeyToggleIsolation { get; set; } = "";
    public string HotkeyPresetMax { get; set; } = "";
    public string HotkeyPresetBalanced { get; set; } = "";
    public string HotkeyPresetSoft { get; set; } = "";
    public bool ShowHotkeyOsdOverlay { get; set; } = true;

    // --- Voice Changer Settings (Preset-driven defaults) ---
    public bool VoiceChangerEnabled { get; set; } = false;
    public VoiceChangerPreset VoicePreset { get; set; } = VoiceChangerPreset.DeepToughGuy;
    public float VcPitchSemitones { get; set; } = -3.5f;
    public float VcBassBoost { get; set; } = 0.72f;
    public float VcRobotDrive { get; set; } = 0.22f;
    public float VcEchoSpace { get; set; } = 0.0f;

    public void ApplyPreset(FilterPreset preset)
    {
        ActivePreset = preset;
        switch (preset)
        {
            case FilterPreset.MaxIsolation:
                // Exact v1.0.0 Maximum Isolation dual-AI pipeline (100% TSE + 90% RNNoise, not harsher)
                NeuralVoiceIsolation = 1.00f;
                AiRnNoiseEnabled = true;
                AiRnNoiseStrength = 0.90f;
                UseHardMaxMask = true;
                VoiceSmoothingAgc = 0.75f;
                SilenceCleanup = 0.65f;
                StudioTonePolish = true;
                break;

            case FilterPreset.Balanced:
                // Pure single-AI TSE-BSRNN without RNNoise -> natural, clean human voice
                NeuralVoiceIsolation = 0.84f;
                AiRnNoiseEnabled = false;
                AiRnNoiseStrength = 0.0f;
                UseHardMaxMask = false;
                VoiceSmoothingAgc = 0.58f;
                SilenceCleanup = 0.35f;
                StudioTonePolish = true;
                break;

            case FilterPreset.SoftStudio:
                // Gentle single-AI TSE-BSRNN without RNNoise -> maximum room warmth & air
                NeuralVoiceIsolation = 0.65f;
                AiRnNoiseEnabled = false;
                AiRnNoiseStrength = 0.0f;
                UseHardMaxMask = false;
                VoiceSmoothingAgc = 0.45f;
                SilenceCleanup = 0.18f;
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
                VcPitchSemitones = -3.5f; VcBassBoost = 0.72f; VcRobotDrive = 0.22f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.RadioHost:
                VcPitchSemitones = -0.8f; VcBassBoost = 0.82f; VcRobotDrive = 0.16f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.DemonBoss:
                VcPitchSemitones = -6.8f; VcBassBoost = 0.85f; VcRobotDrive = 0.55f; VcEchoSpace = 0.45f;
                break;
            case VoiceChangerPreset.Chipmunk:
                VcPitchSemitones = +7.0f; VcBassBoost = 0.0f; VcRobotDrive = 0.04f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.HighAnime:
                VcPitchSemitones = +3.8f; VcBassBoost = 0.0f; VcRobotDrive = 0.0f; VcEchoSpace = 0.06f;
                break;
            case VoiceChangerPreset.CyborgRobot:
                VcPitchSemitones = -1.2f; VcBassBoost = 0.25f; VcRobotDrive = 0.78f; VcEchoSpace = 0.55f;
                break;
            case VoiceChangerPreset.SwatRadio:
                VcPitchSemitones = -0.4f; VcBassBoost = 0.0f; VcRobotDrive = 0.65f; VcEchoSpace = 0.0f;
                break;
            case VoiceChangerPreset.VintagePhone:
                VcPitchSemitones = 0.0f; VcBassBoost = 0.0f; VcRobotDrive = 0.45f; VcEchoSpace = 0.0f;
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
            case VoiceChangerPreset.GhostHorror:
                VcPitchSemitones = -2.2f; VcBassBoost = 0.15f; VcRobotDrive = 0.32f; VcEchoSpace = 0.82f;
                break;
        }
    }

    public FilterSettings Clone() => (FilterSettings)MemberwiseClone();
}
