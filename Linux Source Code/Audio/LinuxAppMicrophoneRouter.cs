namespace SoloVoice.Audio;

public sealed record AppMicRoutingSnapshot(
    IReadOnlyList<string> ActiveFilteredAppNames,
    IReadOnlyList<string> DirectRawBypassAppNames,
    int ProtectedAppCount)
{
    public static readonly AppMicRoutingSnapshot Empty = new([], [], 0);
}

/// <summary>
/// Per-application PipeWire / PulseAudio recording stream (`source-outputs`) inspector and router.
/// Automatically moves active voice chat, browser, streaming, and game microphone streams onto
/// `solovoice_ai_mic` ("SoloVoice AI Microphone"), excludes Linux system sound settings &amp; browsers
/// from false raw-mic warnings, and restores physical mic streams cleanly on exit.
/// </summary>
public sealed class AppMicrophoneRouter
{
    private enum ProcessMicCategory
    {
        LinuxSystemOrSoundPanel,
        WebBrowser,
        ConfigurableVoiceOrRecordingApp,
        OtherNonConfigurableApp
    }

    private readonly record struct ProcessClassification(
        ProcessMicCategory Category,
        string? FriendlyDisplayName);

    private sealed class SourceOutputEntry
    {
        public uint StreamId;
        public uint SourceNumericIndex;
        public uint ProcessId;
        public string AppName = "";
        public string ProcessBinary = "";
        public bool Corked;
    }

    private static readonly HashSet<string> LinuxSystemProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "solovoice", "pipewire", "pipewire-pulse", "pipewire-media-session", "wireplumber", "pulseaudio",
        "pavucontrol", "pavucontrol-qt", "pwvucontrol", "helvum", "qpwgraph", "easyeffects",
        "gnome-control-center", "gnome-shell", "systemsettings", "plasmashell", "kded5", "kded6",
        "xfce4-pulseaudio-plugin", "mate-volume-control", "cinnamon-settings",
        "xdg-desktop-portal", "xdg-desktop-portal-gnome", "xdg-desktop-portal-kde", "xdg-desktop-portal-gtk",
        "speech-dispatcher", "orca", "alsactl", "pactl", "parec", "pw-record", "pw-cat"
    };

    private static readonly Dictionary<string, string> WebBrowserProcessMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Chrome",
        ["google-chrome"] = "Chrome",
        ["google-chrome-stable"] = "Chrome",
        ["chromium"] = "Chromium",
        ["chromium-browser"] = "Chromium",
        ["firefox"] = "Firefox",
        ["firefox-bin"] = "Firefox",
        ["firefox-esr"] = "Firefox",
        ["msedge"] = "Edge",
        ["microsoft-edge"] = "Edge",
        ["opera"] = "Opera",
        ["brave"] = "Brave",
        ["brave-browser"] = "Brave",
        ["vivaldi"] = "Vivaldi",
        ["vivaldi-bin"] = "Vivaldi",
        ["yandex_browser"] = "Yandex Browser",
        ["librewolf"] = "LibreWolf",
        ["waterfox"] = "Waterfox",
        ["floorp"] = "Floorp",
        ["zen"] = "Zen Browser",
        [" zen-bin"] = "Zen Browser",
        ["thorium-browser"] = "Thorium",
        ["epiphany"] = "GNOME Web",
        ["falkon"] = "Falkon",
        ["qutebrowser"] = "qutebrowser"
    };

    private static readonly Dictionary<string, string> ConfigurableVoiceAppMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["discord"] = "Discord",
        ["discordptb"] = "Discord PTB",
        ["discordcanary"] = "Discord Canary",
        ["vesktop"] = "Vesktop",
        ["armcord"] = "ArmCord",
        ["legcord"] = "Legcord",
        ["equibop"] = "Equibop",
        ["telegram-desktop"] = "Telegram",
        ["telegram"] = "Telegram",
        ["ayugram-desktop"] = "AyuGram",
        ["64gram-desktop"] = "64Gram",
        ["kotatogram-desktop"] = "Kotatogram",
        ["signal-desktop"] = "Signal",
        ["signal"] = "Signal",
        ["viber"] = "Viber",
        ["whatsapp"] = "WhatsApp",
        ["element-desktop"] = "Element",
        ["element"] = "Element",
        ["slack"] = "Slack",
        ["zoom"] = "Zoom",
        ["teams-for-linux"] = "Microsoft Teams",
        ["teams"] = "Microsoft Teams",
        ["skypeforlinux"] = "Skype",
        ["webex"] = "Cisco Webex",
        ["mumble"] = "Mumble",
        ["ts3client_linux_amd64"] = "TeamSpeak 3",
        ["teamspeak"] = "TeamSpeak",
        ["ts6"] = "TeamSpeak",
        ["jitsi-meet-desktop"] = "Jitsi Meet",
        ["linphone"] = "Linphone",
        ["jami"] = "Jami",
        ["qtox"] = "qTox",
        ["obs"] = "OBS Studio",
        ["audacity"] = "Audacity",
        ["tenacity"] = "Tenacity",
        ["ocenaudio"] = "ocenaudio",
        ["reaper"] = "REAPER",
        ["ardour"] = "Ardour",
        ["bitwig-studio"] = "Bitwig Studio",
        ["kdenlive"] = "Kdenlive",
        ["shotcut"] = "Shotcut",
        ["resolve"] = "DaVinci Resolve",
        ["steam"] = "Steam",
        ["steamwebhelper"] = "Steam",
        ["cs2"] = "CS2",
        ["dota2"] = "Dota 2",
        ["hl2_linux"] = "Source Game",
        ["tf_linux64"] = "Team Fortress 2",
        ["vrchat.exe"] = "VRChat",
        ["r5apex.exe"] = "Apex Legends",
        ["overwatch.exe"] = "Overwatch 2",
        ["helldivers2.exe"] = "Helldivers 2",
        ["phasmophobia.exe"] = "Phasmophobia",
        ["lethal company.exe"] = "Lethal Company",
        ["repo.exe"] = "R.E.P.O."
    };

    private readonly uint _ownPid = (uint)Environment.ProcessId;
    private readonly object _lock = new();
    private readonly Dictionary<uint, int> _moveAttemptsByPid = [];
    private readonly HashSet<uint> _movedStreamIds = [];

    public static bool ShouldWarnDirectRawMicForProcessName(string? processBinary, string? appName, out string friendlyName)
    {
        var cls = ClassifyProcess(processBinary, appName);
        if (cls.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
            !string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
        {
            friendlyName = cls.FriendlyDisplayName;
            return true;
        }
        friendlyName = "";
        return false;
    }

    private static ProcessClassification ClassifyProcess(string? processBinary, string? appName)
    {
        string bin = NormalizeBinaryKey(processBinary);
        string app = (appName ?? "").Trim();

        if (!string.IsNullOrEmpty(bin) && LinuxSystemProcessNames.Contains(bin))
            return new ProcessClassification(ProcessMicCategory.LinuxSystemOrSoundPanel, null);

        if (!string.IsNullOrEmpty(app) && LinuxSystemProcessNames.Contains(app))
            return new ProcessClassification(ProcessMicCategory.LinuxSystemOrSoundPanel, null);

        if (!string.IsNullOrEmpty(bin) && WebBrowserProcessMap.TryGetValue(bin, out string? browserName))
            return new ProcessClassification(ProcessMicCategory.WebBrowser, browserName);

        if (app.Contains("Chromium", StringComparison.OrdinalIgnoreCase) ||
            app.Contains("Firefox", StringComparison.OrdinalIgnoreCase) ||
            app.Contains("Chrome", StringComparison.OrdinalIgnoreCase) ||
            app.Contains("WEBRTC VoiceEngine", StringComparison.OrdinalIgnoreCase) && WebBrowserProcessMap.ContainsKey(bin))
        {
            return new ProcessClassification(ProcessMicCategory.WebBrowser, string.IsNullOrEmpty(app) ? "Browser" : app);
        }

        if (!string.IsNullOrEmpty(bin) && ConfigurableVoiceAppMap.TryGetValue(bin, out string? voiceFriendly))
            return new ProcessClassification(ProcessMicCategory.ConfigurableVoiceOrRecordingApp, voiceFriendly);

        if (!string.IsNullOrEmpty(app))
        {
            foreach (var kv in ConfigurableVoiceAppMap)
            {
                if (app.Equals(kv.Value, StringComparison.OrdinalIgnoreCase) ||
                    app.Equals(kv.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return new ProcessClassification(ProcessMicCategory.ConfigurableVoiceOrRecordingApp, kv.Value);
                }
            }
        }

        string fallbackLabel = !string.IsNullOrWhiteSpace(app) ? app : bin;
        return new ProcessClassification(ProcessMicCategory.OtherNonConfigurableApp, fallbackLabel);
    }

    private static string NormalizeBinaryKey(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "";
        string name = Path.GetFileName(raw.Trim().Trim('"'));
        return name.Trim();
    }

    public AppMicRoutingSnapshot EnforceVirtualMicrophoneForAllApps(
        IReadOnlyList<AudioDeviceInfo> captureDevices,
        bool autoRouteStreams)
    {
        var virtualMic = AudioDeviceManager.FindVirtualCableCaptureEndpoint(captureDevices);
        if (virtualMic == null)
            return AppMicRoutingSnapshot.Empty;

        var streams = QueryActiveSourceOutputs();
        if (streams.Count == 0)
        {
            lock (_lock)
            {
                _moveAttemptsByPid.Clear();
            }
            return AppMicRoutingSnapshot.Empty;
        }

        var virtualSourceIndices = captureDevices
            .Where(d => d.IsVirtualCable)
            .Select(d => d.NumericIndex)
            .ToHashSet();

        var physicalSourceIndices = captureDevices
            .Where(d => !d.IsVirtualCable && !d.IsMonitorSource)
            .Select(d => d.NumericIndex)
            .ToHashSet();

        var filteredApps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var bypassApps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var s in streams)
        {
            if (s.ProcessId == _ownPid || s.Corked)
                continue;

            var cls = ClassifyProcess(s.ProcessBinary, s.AppName);
            if (cls.Category == ProcessMicCategory.LinuxSystemOrSoundPanel)
                continue;

            if (virtualSourceIndices.Contains(s.SourceNumericIndex))
            {
                if (!string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
                    filteredApps.Add(cls.FriendlyDisplayName);

                lock (_lock)
                {
                    if (s.ProcessId != 0)
                        _moveAttemptsByPid.Remove(s.ProcessId);
                }
                continue;
            }

            if (!physicalSourceIndices.Contains(s.SourceNumericIndex))
                continue;

            // Stream is currently recording from a raw physical microphone!
            if (autoRouteStreams)
            {
                int attempts;
                lock (_lock)
                {
                    attempts = s.ProcessId != 0 && _moveAttemptsByPid.TryGetValue(s.ProcessId, out int prev) ? prev + 1 : 1;
                    if (s.ProcessId != 0)
                        _moveAttemptsByPid[s.ProcessId] = attempts;
                }

                if (attempts <= 2)
                {
                    var (movedOk, _) = AudioDeviceManager.RunPactl([
                        "move-source-output",
                        s.StreamId.ToString(),
                        virtualMic.Id
                    ]);

                    if (movedOk)
                    {
                        lock (_lock) { _movedStreamIds.Add(s.StreamId); }
                        if (!string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
                            filteredApps.Add(cls.FriendlyDisplayName);
                        continue;
                    }
                }
            }

            if (cls.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
                !string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
            {
                bypassApps.Add(cls.FriendlyDisplayName);
            }
        }

        int protectedCount;
        lock (_lock)
        {
            protectedCount = _movedStreamIds.Count;
        }

        return new AppMicRoutingSnapshot(filteredApps.ToList(), bypassApps.ToList(), protectedCount);
    }

    public void RestoreAllStreamsToRealMic(string? realMicId)
    {
        if (string.IsNullOrWhiteSpace(realMicId))
            return;

        foreach (var s in QueryActiveSourceOutputs())
        {
            if (s.ProcessId == _ownPid)
                continue;
            var cls = ClassifyProcess(s.ProcessBinary, s.AppName);
            if (cls.Category == ProcessMicCategory.LinuxSystemOrSoundPanel)
                continue;

            AudioDeviceManager.RunPactl(["move-source-output", s.StreamId.ToString(), realMicId]);
        }

        lock (_lock)
        {
            _movedStreamIds.Clear();
            _moveAttemptsByPid.Clear();
        }
    }

    private static List<SourceOutputEntry> QueryActiveSourceOutputs()
    {
        var (ok, text) = AudioDeviceManager.RunPactl(["list", "source-outputs"]);
        if (!ok || string.IsNullOrWhiteSpace(text))
            return [];

        var list = new List<SourceOutputEntry>();
        SourceOutputEntry? cur = null;

        foreach (string rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (rawLine.StartsWith("Source Output #", StringComparison.Ordinal))
            {
                if (cur != null) list.Add(cur);
                uint.TryParse(rawLine["Source Output #".Length..].Trim(), out uint id);
                cur = new SourceOutputEntry { StreamId = id };
                continue;
            }

            if (cur == null)
                continue;

            string trimmed = rawLine.Trim();
            if (trimmed.StartsWith("Source:", StringComparison.Ordinal))
            {
                uint.TryParse(trimmed["Source:".Length..].Trim(), out cur.SourceNumericIndex);
            }
            else if (trimmed.StartsWith("Corked:", StringComparison.Ordinal))
            {
                cur.Corked = trimmed["Corked:".Length..].Trim().Equals("yes", StringComparison.OrdinalIgnoreCase);
            }
            else if (trimmed.StartsWith("application.name =", StringComparison.Ordinal))
            {
                cur.AppName = ExtractQuotedValue(trimmed);
            }
            else if (trimmed.StartsWith("application.process.binary =", StringComparison.Ordinal))
            {
                cur.ProcessBinary = ExtractQuotedValue(trimmed);
            }
            else if (trimmed.StartsWith("application.process.id =", StringComparison.Ordinal))
            {
                uint.TryParse(ExtractQuotedValue(trimmed), out cur.ProcessId);
            }
        }

        if (cur != null)
            list.Add(cur);

        return list;
    }

    private static string ExtractQuotedValue(string line)
    {
        int eq = line.IndexOf('=');
        if (eq < 0) return "";
        return line[(eq + 1)..].Trim().Trim('"');
    }
}
