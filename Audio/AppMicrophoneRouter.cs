using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace SoloVoice.Audio;

public sealed record AppMicRoutingSnapshot(
    IReadOnlyList<string> ActiveFilteredAppNames,
    IReadOnlyList<string> DirectRawBypassAppNames,
    int ProtectedAppCount)
{
    public static readonly AppMicRoutingSnapshot Empty = new([], [], 0);
}

/// <summary>
/// Per-application WASAPI capture session inspector and Windows AudioPolicyConfig router.
/// Automatically binds voice apps, games, and browsers to CABLE Output across Console,
/// Multimedia, and Communications roles, detects configurable voice/call/recording apps
/// bypassing the virtual cable directly (while excluding browsers and built-in Windows OS apps),
/// and restores system defaults cleanly on exit.
/// </summary>
public sealed class AppMicrophoneRouter
{
    private enum ProcessMicCategory
    {
        WindowsSystemOrBuiltIn,
        WebBrowser,
        ConfigurableVoiceOrRecordingApp,
        OtherNonConfigurableApp
    }

    private readonly record struct ProcessClassification(
        ProcessMicCategory Category,
        string? FriendlyDisplayName);

    private sealed class PolicyFactoryHandle : IDisposable
    {
        private IntPtr _rawPtr;
        private IAudioPolicyConfigFactory21H2? _modern;
        private IAudioPolicyConfigFactoryDownlevel? _downlevel;

        public static PolicyFactoryHandle? TryOpen()
        {
            const string className = "Windows.Media.Internal.AudioPolicyConfig";
            if (NativeMethods.WindowsCreateString(className, (uint)className.Length, out IntPtr hstring) != 0 || hstring == IntPtr.Zero)
                return null;

            try
            {
                Guid iidModern = WasapiGuids.IID_IAudioPolicyConfigFactory21H2;
                if (NativeMethods.RoGetActivationFactory(hstring, ref iidModern, out IntPtr factory) == 0 && factory != IntPtr.Zero)
                {
                    if (Marshal.GetObjectForIUnknown(factory) is IAudioPolicyConfigFactory21H2 modern)
                    {
                        return new PolicyFactoryHandle
                        {
                            _rawPtr = factory,
                            _modern = modern
                        };
                    }
                    Marshal.Release(factory);
                }

                Guid iidDownlevel = WasapiGuids.IID_IAudioPolicyConfigFactoryDownlevel;
                if (NativeMethods.RoGetActivationFactory(hstring, ref iidDownlevel, out IntPtr factory2) == 0 && factory2 != IntPtr.Zero)
                {
                    if (Marshal.GetObjectForIUnknown(factory2) is IAudioPolicyConfigFactoryDownlevel downlevel)
                    {
                        return new PolicyFactoryHandle
                        {
                            _rawPtr = factory2,
                            _downlevel = downlevel
                        };
                    }
                    Marshal.Release(factory2);
                }
            }
            catch
            {
            }
            finally
            {
                NativeMethods.WindowsDeleteString(hstring);
            }

            return null;
        }

        public string GetPersistedCapture(uint pid, ERole role)
        {
            IntPtr deviceId = IntPtr.Zero;
            try
            {
                int hr;
                if (_modern != null)
                    hr = _modern.GetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, role, out deviceId);
                else if (_downlevel != null)
                    hr = _downlevel.GetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, role, out deviceId);
                else
                    return "";

                if (hr != 0 || deviceId == IntPtr.Zero)
                    return "";

                IntPtr buf = NativeMethods.WindowsGetStringRawBuffer(deviceId, out uint length);
                return (buf != IntPtr.Zero && length > 0)
                    ? (Marshal.PtrToStringUni(buf, (int)length) ?? "")
                    : "";
            }
            catch
            {
                return "";
            }
            finally
            {
                if (deviceId != IntPtr.Zero)
                    NativeMethods.WindowsDeleteString(deviceId);
            }
        }

        public bool IsCaptureBoundToAllRoles(uint pid, string expectedEndpointId)
        {
            string c1 = GetPersistedCapture(pid, ERole.eConsole);
            string c2 = GetPersistedCapture(pid, ERole.eMultimedia);
            string c3 = GetPersistedCapture(pid, ERole.eCommunications);
            return c1.Contains(expectedEndpointId, StringComparison.OrdinalIgnoreCase)
                   && c2.Contains(expectedEndpointId, StringComparison.OrdinalIgnoreCase)
                   && c3.Contains(expectedEndpointId, StringComparison.OrdinalIgnoreCase);
        }

        public bool HasCaptureBindingMatching(uint pid, string cableOutEndpointId)
        {
            ReadOnlySpan<ERole> roles = [ERole.eConsole, ERole.eMultimedia, ERole.eCommunications];
            foreach (ERole role in roles)
            {
                string persisted = GetPersistedCapture(pid, role);
                if (!string.IsNullOrWhiteSpace(persisted) &&
                    persisted.Contains(cableOutEndpointId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public bool SetCaptureAllRoles(uint pid, IntPtr hstringDeviceId)
        {
            try
            {
                int r1, r2, r3;
                if (_modern != null)
                {
                    r1 = _modern.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eConsole, hstringDeviceId);
                    r2 = _modern.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eMultimedia, hstringDeviceId);
                    r3 = _modern.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eCommunications, hstringDeviceId);
                }
                else if (_downlevel != null)
                {
                    r1 = _downlevel.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eConsole, hstringDeviceId);
                    r2 = _downlevel.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eMultimedia, hstringDeviceId);
                    r3 = _downlevel.SetPersistedDefaultAudioEndpoint(pid, EDataFlow.eCapture, ERole.eCommunications, hstringDeviceId);
                }
                else
                {
                    return false;
                }

                return r1 == 0 || r2 == 0 || r3 == 0;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            if (_modern != null)
            {
                try { Marshal.ReleaseComObject(_modern); } catch { }
                _modern = null;
            }
            if (_downlevel != null)
            {
                try { Marshal.ReleaseComObject(_downlevel); } catch { }
                _downlevel = null;
            }
            if (_rawPtr != IntPtr.Zero)
            {
                try { Marshal.Release(_rawPtr); } catch { }
                _rawPtr = IntPtr.Zero;
            }
        }
    }

    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    private const uint TH32CS_SNAPPROCESS = 0x00000002;
    private static readonly IntPtr INVALID_HANDLE_VALUE = new(-1);
    private const string DevInterfaceAudioCapture = "{2eef81be-33fa-4800-9670-1cd474972c3f}";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct PROCESSENTRY32W
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public nuint th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        public fixed char szExeFile[260];
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern unsafe bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, char* lpExeName, ref uint lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private static readonly string WindowsDirectoryPrefix = BuildWindowsDirectoryPrefix();

    private static readonly HashSet<string> ProactiveVoiceProcessNameSet = new(StringComparer.OrdinalIgnoreCase)
    {
        "Discord", "DiscordPTB", "DiscordCanary", "Vesktop",
        "Telegram", "AyuGram", "64Gram", "Unigram",
        "WhatsApp", "WhatsApp.Root",
        "Teams", "ms-teams", "msteams",
        "Zoom", "Skype", "Slack", "Viber", "Signal", "Element",
        "ts3client_win64", "TeamSpeak", "Mumble", "webex",
        "obs64", "obs32", "Audacity", "reaper",
        "steam", "steamwebhelper", "cs2", "dota2"
    };

    // Built-in Windows OS components, Settings pages, shell hosts, dictation/voice-typing services, and inbox utilities.
    // These must NEVER be modified via AudioPolicyConfig and must NEVER trigger raw-microphone bypass warnings.
    private static readonly HashSet<string> WindowsSystemProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "solovoice", "system", "idle", "audiodg", "svchost", "explorer",
        "systemsettings", "systemsettingsbroker", "systemsettingsadminflows",
        "control", "rundll32", "mmsys", "sndvol",
        "sihost", "shellexperiencehost", "startmenuexperiencehost", "shellhost",
        "searchhost", "searchapp", "searchui", "searchindexer", "searchprotocolhost",
        "textinputhost", "voiceaccess", "speechruntime", "speechuxwiz", "sapisvr",
        "cortana", "copilot", "m365copilot", "narrator", "magnify", "osk",
        "ctfmon", "chsime", "tabtip", "wisptis", "dwm", "csrss", "wininit", "winlogon",
        "lsass", "services", "smss", "fontdrvhost", "spoolsv", "dllhost", "conhost", "openconsole",
        "cmd", "powershell", "pwsh", "windowsterminal", "wt",
        "applicationframehost", "runtimebroker", "backgroundtaskhost", "taskhostw", "wmiprvse",
        "msiexec", "consent", "smartscreen", "taskmgr", "perfmon", "resmon",
        "lockapp", "widgets", "widgetservice",
        "gamebar", "gamebarftserver", "gamebarpresencewriter", "xboxgamebar", "xboxpcapp", "xboxstat",
        "bcastdvr", "broadcastdvr", "snippingtool", "screenclippinghost",
        "windowscamera", "camera", "soundrecorder", "windowssoundrecorder", "voicerecorder",
        "photos", "calculator", "calculatorapp", "notepad", "mspaint",
        "securityhealthsystray", "securityhealthservice", "mpcmdrun", "msmpeng", "nissrv",
        "wuauclt", "usoclient", "tiworker", "trustedinstaller", "cleanmgr", "werfault", "wermgr",
        "comppkgsrv", "useroobebroker", "uhssvc", "mousocoreworker", "aggregatorhost",
        "crossdeviceservice", "phoneexperiencehost",
        "ravcpl64", "rtkauduservice64", "rtkuwp", "fmapp"
    };

    private static readonly string[] WindowsInboxPackagePrefixes =
    [
        "microsoft.windows.",
        "microsoftwindows.",
        "microsoft.xbox",
        "microsoft.gamingapp",
        "microsoft.gamingservices",
        "microsoft.screensketch",
        "microsoft.bing",
        "microsoft.microsoftedge",
        "microsoft.copilot",
        "microsoft.yourphone",
        "microsoft.zunemusic",
        "microsoft.zunevideo",
        "microsoft.windowssoundrecorder",
        "microsoft.windowscamera",
        "microsoft.sechealthui",
        "microsoft.desktopappinstaller",
        "microsoft.ui.xaml"
    ];

    // Web browsers & embedded WebView runtimes: browsers only expose per-site microphone permissions rather than a global
    // app audio-device configuration menu, and browser voice search / voice typing opens short raw capture bursts.
    // Never trigger raw-microphone bypass warnings for browsers.
    private static readonly Dictionary<string, string> WebBrowserProcessMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Chrome",
        ["googlechrome"] = "Chrome",
        ["chromium"] = "Chromium",
        ["ungoogled-chromium"] = "Chromium",
        ["msedge"] = "Edge",
        ["microsoftedge"] = "Edge",
        ["microsoftedgecp"] = "Edge",
        ["msedgewebview2"] = "",
        ["webviewhost"] = "",
        ["firefox"] = "Firefox",
        ["opera"] = "Opera",
        ["opera_gx"] = "Opera GX",
        ["operagx"] = "Opera GX",
        ["brave"] = "Brave",
        ["vivaldi"] = "Vivaldi",
        ["browser"] = "Yandex Browser",
        ["yandex"] = "Yandex Browser",
        ["yandexbrowser"] = "Yandex Browser",
        ["arc"] = "Arc",
        ["tor"] = "Tor Browser",
        ["torbrowser"] = "Tor Browser",
        ["waterfox"] = "Waterfox",
        ["librewolf"] = "LibreWolf",
        ["floorp"] = "Floorp",
        ["zen"] = "Zen Browser",
        ["thorium"] = "Thorium",
        ["palemoon"] = "Pale Moon",
        ["seamonkey"] = "SeaMonkey",
        ["basilisk"] = "Basilisk",
        ["maxthon"] = "Maxthon",
        ["ucbrowser"] = "UC Browser",
        ["whale"] = "Naver Whale",
        ["naverwhale"] = "Naver Whale",
        ["slimjet"] = "Slimjet",
        ["centbrowser"] = "Cent Browser",
        ["iron"] = "SRWare Iron",
        ["comodo_dragon"] = "Comodo Dragon",
        ["dragon"] = "Comodo Dragon",
        ["avastbrowser"] = "Avast Browser",
        ["avgbrowser"] = "AVG Browser",
        ["ccleanerbrowser"] = "CCleaner Browser",
        ["duckduckgo"] = "DuckDuckGo",
        ["sidekick"] = "Sidekick",
        ["wavebox"] = "Wavebox",
        ["min"] = "Min Browser",
        ["falkon"] = "Falkon",
        ["midori"] = "Midori",
        ["qutebrowser"] = "qutebrowser",
        ["k-meleon"] = "K-Meleon",
        ["iexplore"] = "Internet Explorer",
        ["island"] = "Island Browser",
        ["comet"] = "Comet",
        ["dia"] = "Dia",
        ["rambox"] = "Rambox",
        ["ferdium"] = "Ferdium",
        ["franz"] = "Franz"
    };

    private static readonly string[] WebBrowserPathMarkers =
    [
        @"\google\chrome\",
        @"\microsoft\edge\",
        @"\microsoft\edgewebview\",
        @"\mozilla firefox\",
        @"\opera\",
        @"\opera gx\",
        @"\bravesoftware\brave-browser\",
        @"\vivaldi\",
        @"\yandex\yandexbrowser\",
        @"\thebrowsercompany\arc\",
        @"\tor browser\",
        @"\waterfox\",
        @"\librewolf\",
        @"\floorp\",
        @"\zen browser\"
    ];

    // Applications that genuinely provide dedicated microphone / audio-input device settings:
    // messengers, VoIP & video conferencing clients, streaming & audio/screen recorders, DAWs, and voice-chat multiplayer games.
    private static readonly Dictionary<string, string> ConfigurableVoiceAppMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // Messengers & Social Voice Calls
        ["discord"] = "Discord",
        ["discordptb"] = "Discord PTB",
        ["discordcanary"] = "Discord Canary",
        ["discorddevelopment"] = "Discord Dev",
        ["vesktop"] = "Vesktop",
        ["armcord"] = "ArmCord",
        ["legcord"] = "Legcord",
        ["lightcord"] = "Lightcord",
        ["dorion"] = "Dorion",
        ["equibop"] = "Equibop",
        ["telegram"] = "Telegram",
        ["ayugram"] = "AyuGram",
        ["64gram"] = "64Gram",
        ["kotatogram"] = "Kotatogram",
        ["unigram"] = "Unigram",
        ["forkgram"] = "Forkgram",
        ["nekogram"] = "Nekogram",
        ["materialgram"] = "MaterialGram",
        ["whatsapp"] = "WhatsApp",
        ["whatsapp.root"] = "WhatsApp",
        ["viber"] = "Viber",
        ["signal"] = "Signal",
        ["skype"] = "Skype",
        ["skypeapp"] = "Skype",
        ["messenger"] = "Messenger",
        ["element"] = "Element",
        ["schildichat"] = "SchildiChat",
        ["guilded"] = "Guilded",
        ["revolt"] = "Revolt",
        ["stoat"] = "Stoat",
        ["vkcalls"] = "VK Calls",
        ["vk"] = "VK Messenger",
        ["vkmessenger"] = "VK Messenger",
        ["max"] = "MAX",
        ["icq"] = "ICQ",
        ["tamtam"] = "TamTam",
        ["tam-tam"] = "TamTam",
        ["yamb"] = "Yandex Messenger",
        ["yandexmessenger"] = "Yandex Messenger",
        ["wechat"] = "WeChat",
        ["weixin"] = "WeChat",
        ["line"] = "LINE",
        ["linedesktop"] = "LINE",
        ["kakaotalk"] = "KakaoTalk",
        ["qq"] = "QQ",
        ["tim"] = "TIM",
        ["kook"] = "KOOK",
        ["oopz"] = "Oopz",
        ["yy"] = "YY Voice",
        ["wire"] = "Wire",
        ["wickr"] = "Wickr",
        ["wickrme"] = "Wickr",
        ["threema"] = "Threema",
        ["session"] = "Session",
        ["jami"] = "Jami",
        ["qtox"] = "qTox",
        ["utox"] = "uTox",
        ["pidgin"] = "Pidgin",

        // Video Conferencing, Business Calls & VoIP Softphones
        ["teams"] = "Microsoft Teams",
        ["ms-teams"] = "Microsoft Teams",
        ["msteams"] = "Microsoft Teams",
        ["zoom"] = "Zoom",
        ["zoom_launcher"] = "Zoom",
        ["cpthost"] = "Zoom",
        ["slack"] = "Slack",
        ["webex"] = "Cisco Webex",
        ["ciscocollabhost"] = "Cisco Webex",
        ["webexmta"] = "Cisco Webex",
        ["atmgr"] = "Cisco Webex",
        ["ciscojabber"] = "Cisco Jabber",
        ["ts3client_win64"] = "TeamSpeak 3",
        ["ts3client_win32"] = "TeamSpeak 3",
        ["teamspeak"] = "TeamSpeak",
        ["ts6"] = "TeamSpeak",
        ["mumble"] = "Mumble",
        ["ventrilo"] = "Ventrilo",
        ["raidcall"] = "RaidCall",
        ["gotomeeting"] = "GoTo Meeting",
        ["g2mcomm"] = "GoTo Meeting",
        ["goto"] = "GoTo",
        ["bluejeans"] = "BlueJeans",
        ["ringcentral"] = "RingCentral",
        ["glip"] = "RingCentral",
        ["8x8 work"] = "8x8 Work",
        ["chime"] = "Amazon Chime",
        ["mattermost"] = "Mattermost",
        ["rocketchat"] = "Rocket.Chat",
        ["rocket.chat"] = "Rocket.Chat",
        ["zulip"] = "Zulip",
        ["dingtalk"] = "DingTalk",
        ["feishu"] = "Feishu",
        ["lark"] = "Lark",
        ["trueconf"] = "TrueConf",
        ["sberjazz"] = "SberJazz",
        ["jazz"] = "SberJazz",
        ["konturtalk"] = "Kontur.Talk",
        ["ktalk"] = "Kontur.Talk",
        ["mtslink"] = "MTS Link",
        ["webinar"] = "MTS Link",
        ["telemost"] = "Yandex Telemost",
        ["yandextelemost"] = "Yandex Telemost",
        ["ivaconnect"] = "IVA Connect",
        ["express"] = "eXpress",
        ["compass"] = "Compass",
        ["pachca"] = "Pachca",
        ["jitsi"] = "Jitsi Meet",
        ["jitsi-meet"] = "Jitsi Meet",
        ["gather"] = "Gather",
        ["around"] = "Around",
        ["tuple"] = "Tuple",
        ["microsip"] = "MicroSIP",
        ["zoiper"] = "Zoiper",
        ["zoiper5"] = "Zoiper",
        ["linphone"] = "Linphone",
        ["3cx"] = "3CX",
        ["3cxphone"] = "3CX",
        ["3cxwin8phone"] = "3CX",
        ["bria"] = "Bria",
        ["eyebeam"] = "eyeBeam",
        ["x-lite"] = "X-Lite",
        ["phonerlite"] = "PhonerLite",
        ["baresip"] = "baresip",
        ["mangotalker"] = "Mango Talker",
        ["zadarma"] = "Zadarma",
        ["bitrix24"] = "Bitrix24",

        // Live Streaming, Audio Recording, DAWs & Video/Screen Recorders with Microphone Settings
        ["obs64"] = "OBS Studio",
        ["obs32"] = "OBS Studio",
        ["obs"] = "OBS Studio",
        ["obs-ffmpeg-mux"] = "OBS Studio",
        ["streamlabs"] = "Streamlabs Desktop",
        ["streamlabs obs"] = "Streamlabs Desktop",
        ["streamlabs desktop"] = "Streamlabs Desktop",
        ["xsplit.core"] = "XSplit Broadcaster",
        ["xsplit.gamecaster"] = "XSplit Gamecaster",
        ["prismlivestudio"] = "PRISM Live Studio",
        ["prism live studio"] = "PRISM Live Studio",
        ["vmix64"] = "vMix",
        ["vmix"] = "vMix",
        ["wirecast"] = "Wirecast",
        ["meldstudio"] = "Meld Studio",
        ["twitchstudio"] = "Twitch Studio",
        ["tiktoklive"] = "TikTok LIVE Studio",
        ["livestudio"] = "TikTok LIVE Studio",
        ["audacity"] = "Audacity",
        ["tenacity"] = "Tenacity",
        ["ocenaudio"] = "ocenaudio",
        ["reaper"] = "REAPER",
        ["audition"] = "Adobe Audition",
        ["adobe audition"] = "Adobe Audition",
        ["fl64"] = "FL Studio",
        ["fl"] = "FL Studio",
        ["ableton live"] = "Ableton Live",
        ["cubase"] = "Cubase",
        ["nuendo"] = "Nuendo",
        ["studio one"] = "Studio One",
        ["protools"] = "Pro Tools",
        ["cakewalk"] = "Cakewalk",
        ["bandlab"] = "BandLab",
        ["mixcraft"] = "Mixcraft",
        ["waveform"] = "Waveform",
        ["ardour"] = "Ardour",
        ["lmms"] = "LMMS",
        ["goldwave"] = "GoldWave",
        ["wavosaur"] = "Wavosaur",
        ["soundforge"] = "Sound Forge",
        ["wavepad"] = "WavePad",
        ["acoustica"] = "Acoustica",
        ["samplitude"] = "Samplitude",
        ["reason"] = "Reason",
        ["bitwig"] = "Bitwig Studio",
        ["bitwig studio"] = "Bitwig Studio",
        ["bandicam"] = "Bandicam",
        ["bdcam"] = "Bandicam",
        ["action"] = "Mirillis Action!",
        ["action_x64"] = "Mirillis Action!",
        ["camtasia"] = "Camtasia",
        ["camtasiastudio"] = "Camtasia",
        ["camrecorder"] = "Camtasia Recorder",
        ["sharex"] = "ShareX",
        ["medal"] = "Medal",
        ["medalencoder"] = "Medal",
        ["outplayed"] = "Outplayed",
        ["icecreamscreenrecorder"] = "Icecream Screen Recorder",
        ["movaviscreenrecorder"] = "Movavi Screen Recorder",
        ["movavi"] = "Movavi",
        ["flashbackrecorder"] = "FlashBack Recorder",
        ["loom"] = "Loom",
        ["descript"] = "Descript",
        ["riverside"] = "Riverside",
        ["krisp"] = "Krisp",
        ["nvidia broadcast"] = "NVIDIA Broadcast",
        ["rtxvoice"] = "NVIDIA RTX Voice",
        ["resolve"] = "DaVinci Resolve",
        ["davinci resolve"] = "DaVinci Resolve",
        ["adobe premiere pro"] = "Adobe Premiere Pro",
        ["premiere"] = "Adobe Premiere Pro",
        ["capcut"] = "CapCut",
        ["vegas"] = "VEGAS Pro",
        ["filmora"] = "Wondershare Filmora",
        ["shotcut"] = "Shotcut",
        ["kdenlive"] = "Kdenlive",

        // Game Voice Launchers & Multiplayer Voice-Chat Games (with in-game Microphone Input settings)
        ["steam"] = "Steam",
        ["steamwebhelper"] = "Steam",
        ["battle.net"] = "Battle.net",
        ["epicgameslauncher"] = "Epic Games",
        ["riotclientservices"] = "Riot Voice",
        ["riotclientux"] = "Riot Voice",
        ["overwolf"] = "Overwolf",
        ["cs2"] = "CS2",
        ["csgo"] = "CS:GO",
        ["dota2"] = "Dota 2",
        ["deadlock"] = "Deadlock",
        ["tf_win64"] = "Team Fortress 2",
        ["hl2"] = "Source Game",
        ["left4dead2"] = "Left 4 Dead 2",
        ["gmod"] = "Garry's Mod",
        ["valorant"] = "Valorant",
        ["valorant-win64-shipping"] = "Valorant",
        ["leagueclient"] = "League of Legends",
        ["fortniteclient-win64-shipping"] = "Fortnite",
        ["r5apex"] = "Apex Legends",
        ["r5apex_dx12"] = "Apex Legends",
        ["overwatch"] = "Overwatch 2",
        ["rustclient"] = "Rust",
        ["tslgame"] = "PUBG",
        ["gta5"] = "GTA V",
        ["gta5_enhanced"] = "GTA V",
        ["fivem"] = "FiveM",
        ["fivem_gtaprocess"] = "FiveM",
        ["ragemp_v"] = "RAGE MP",
        ["altv"] = "alt:V",
        ["robloxplayerbeta"] = "Roblox",
        ["cod"] = "Call of Duty",
        ["modernwarfare"] = "Call of Duty",
        ["rainbowsix"] = "Rainbow Six Siege",
        ["rainbowsix_vulkan"] = "Rainbow Six Siege",
        ["escapefromtarkov"] = "Escape from Tarkov",
        ["dayz_x64"] = "DayZ",
        ["vrchat"] = "VRChat",
        ["recroom"] = "Rec Room",
        ["phasmophobia"] = "Phasmophobia",
        ["lethal company"] = "Lethal Company",
        ["content warning"] = "Content Warning",
        ["repo"] = "R.E.P.O.",
        ["peak"] = "PEAK",
        ["helldivers2"] = "Helldivers 2",
        ["squadgame"] = "Squad",
        ["hll-win64-shipping"] = "Hell Let Loose",
        ["armareforger"] = "Arma Reforger",
        ["arma3_x64"] = "Arma 3",
        ["arma3"] = "Arma 3",
        ["huntgame"] = "Hunt: Showdown",
        ["seaofthieves"] = "Sea of Thieves",
        ["sotgame"] = "Sea of Thieves",
        ["destiny2"] = "Destiny 2",
        ["warframe.x64"] = "Warframe",
        ["arkascended"] = "ARK: Survival Ascended",
        ["shootergame"] = "ARK",
        ["scum"] = "SCUM",
        ["insurgencyclient-win64-shipping"] = "Insurgency: Sandstorm",
        ["readyornot-win64-shipping"] = "Ready or Not",
        ["sixdays-win64-shipping"] = "Six Days in Fallujah",
        ["goose goose duck"] = "Goose Goose Duck",
        ["among us"] = "Among Us",
        ["lockdown protocol"] = "Lockdown Protocol",
        ["marvel-win64-shipping"] = "Marvel Rivals",
        ["thefinals"] = "THE FINALS",
        ["deltaforceclient-win64-shipping"] = "Delta Force",
        ["arenabreakoutinfinite"] = "Arena Breakout",
        ["starcitizen"] = "Star Citizen",
        ["eso64"] = "Elder Scrolls Online",
        ["newworld"] = "New World",
        ["oncehuman"] = "Once Human",
        ["palworld-win64-shipping"] = "Palworld"
    };

    private static readonly (string Prefix, string FriendlyName)[] ConfigurableVoiceAppPrefixes =
    [
        ("fivem_", "FiveM"),
        ("cubase", "Cubase"),
        ("nuendo", "Nuendo"),
        ("vegas", "VEGAS Pro"),
        ("protools", "Pro Tools"),
        ("studio one", "Studio One"),
        ("ableton live", "Ableton Live"),
        ("teamspeak", "TeamSpeak"),
        ("ts3client", "TeamSpeak 3"),
        ("zoiper", "Zoiper"),
        ("3cx", "3CX"),
        ("xsplit.", "XSplit"),
        ("streamlabs", "Streamlabs Desktop"),
        ("camtasia", "Camtasia"),
        ("bandicam", "Bandicam")
    ];

    private static readonly string[] VirtualKeywords =
    [
        "cable", "vb-audio", "voicemeeter", "virtual", "vac ", "line 1", "steam streaming", "sonar"
    ];

    private readonly uint _ownPid = (uint)Environment.ProcessId;
    private readonly object _stateLock = new();
    private readonly HashSet<uint> _redirectedPids = [];
    private readonly Dictionary<uint, (int Attempts, long LastRawActiveTick)> _rawBypassState = [];
    private readonly Dictionary<uint, ProcessClassification> _persistentPidCache = [];
    private int _scanCounter;
    private long _lastProactiveSnapshotTick;

    private static string BuildWindowsDirectoryPrefix()
    {
        try
        {
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!string.IsNullOrWhiteSpace(winDir))
                return winDir.TrimEnd('\\', '/') + "\\";
        }
        catch
        {
        }
        return @"C:\Windows\";
    }

    public static string BuildCaptureInterfaceId(string endpointId) =>
        $@"\\?\SWD#MMDEVAPI#{endpointId}#{DevInterfaceAudioCapture}";

    public static bool IsAudioPolicySupported() =>
        RunOnMta(() =>
        {
            using var handle = PolicyFactoryHandle.TryOpen();
            if (handle == null)
                return false;

            // Exercise both GetPersistedDefaultAudioEndpoint (vtable[26]) and SetPersistedDefaultAudioEndpoint (vtable[25])
            // on our own PID (no-op when unbound) to guarantee COM vtable alignment on both Windows 10 and Windows 11.
            uint selfPid = (uint)Environment.ProcessId;
            string cur = handle.GetPersistedCapture(selfPid, ERole.eConsole);
            if (string.IsNullOrEmpty(cur))
                _ = handle.SetCaptureAllRoles(selfPid, IntPtr.Zero);
            return true;
        });

    /// <summary>
    /// Determines whether an application that is capturing directly from a raw physical microphone
    /// should trigger an on-screen / banner bypass warning.
    /// Returns false for all web browsers (e.g. Chrome voice input), all built-in Windows OS / Settings
    /// apps (e.g. SystemSettings, Voice Typing, rundll32), and background utilities without mic settings.
    /// Returns true ONLY for configurable voice, call, conferencing, recording/streaming, and voice-chat game apps.
    /// </summary>
    public static bool ShouldWarnDirectRawMicForProcessName(
        string? processName,
        string? executablePath,
        out string friendlyName)
    {
        var classification = ClassifyProcess(processName, executablePath);
        if (classification.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
            !string.IsNullOrWhiteSpace(classification.FriendlyDisplayName))
        {
            friendlyName = classification.FriendlyDisplayName;
            return true;
        }

        friendlyName = "";
        return false;
    }

    private static ProcessClassification ClassifyProcess(string? rawProcessName, string? executablePath)
    {
        string key = NormalizeProcessKey(rawProcessName, executablePath);
        if (string.IsNullOrWhiteSpace(key))
            return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);

        string normalizedPath = string.IsNullOrWhiteSpace(executablePath)
            ? ""
            : executablePath.Trim().Replace('/', '\\');

        // 1. Hard-exclude built-in Windows OS processes, Windows Sound Settings, Speech/Voice Typing, and C:\Windows\* binaries
        if (WindowsSystemProcessNames.Contains(key))
            return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);

        if (normalizedPath.Length > 0)
        {
            if (normalizedPath.StartsWith(WindowsDirectoryPrefix, StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.Contains(@":\Windows\", StringComparison.OrdinalIgnoreCase))
            {
                return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);
            }

            int winAppsIdx = normalizedPath.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase);
            if (winAppsIdx >= 0)
            {
                string pkgRest = normalizedPath[(winAppsIdx + @"\WindowsApps\".Length)..];
                foreach (string inboxPrefix in WindowsInboxPackagePrefixes)
                {
                    if (pkgRest.StartsWith(inboxPrefix, StringComparison.OrdinalIgnoreCase))
                        return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);
                }
            }
        }

        // 2. Hard-exclude all web browsers & WebView runtimes from raw-mic bypass warnings
        if (WebBrowserProcessMap.TryGetValue(key, out string? browserDisplay))
        {
            return new ProcessClassification(
                ProcessMicCategory.WebBrowser,
                string.IsNullOrWhiteSpace(browserDisplay) ? null : browserDisplay);
        }

        if (normalizedPath.Length > 0)
        {
            foreach (string marker in WebBrowserPathMarkers)
            {
                if (normalizedPath.Contains(marker, StringComparison.OrdinalIgnoreCase))
                {
                    return new ProcessClassification(ProcessMicCategory.WebBrowser, key);
                }
            }
        }

        // 3. Match configurable messengers, VoIP/conferencing apps, audio/video recorders, streamers, DAWs & voice-chat games
        if (ConfigurableVoiceAppMap.TryGetValue(key, out string? voiceAppName))
        {
            return new ProcessClassification(ProcessMicCategory.ConfigurableVoiceOrRecordingApp, voiceAppName);
        }

        foreach (var (prefix, prefixFriendly) in ConfigurableVoiceAppPrefixes)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return new ProcessClassification(ProcessMicCategory.ConfigurableVoiceOrRecordingApp, prefixFriendly);
        }

        // 4. Other desktop apps without known microphone input settings (no false bypass warnings)
        return new ProcessClassification(ProcessMicCategory.OtherNonConfigurableApp, rawProcessName?.Trim());
    }

    private static string NormalizeProcessKey(string? rawProcessName, string? executablePath)
    {
        string candidate = rawProcessName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(candidate) && !string.IsNullOrWhiteSpace(executablePath))
        {
            try
            {
                candidate = Path.GetFileNameWithoutExtension(executablePath) ?? "";
            }
            catch
            {
                candidate = "";
            }
        }

        if (candidate.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            candidate = candidate[..^4];

        return candidate.Trim();
    }

    public AppMicRoutingSnapshot EnforceVirtualCableForAllApps(string? cableOutEndpointId)
    {
        if (string.IsNullOrWhiteSpace(cableOutEndpointId))
            return AppMicRoutingSnapshot.Empty;

        string targetId = cableOutEndpointId;
        return RunOnMta(() => EnforceCoreMta(targetId));
    }

    public AppMicRoutingSnapshot InspectCaptureSessionsOnly(string? cableOutEndpointId)
    {
        if (string.IsNullOrWhiteSpace(cableOutEndpointId))
            return AppMicRoutingSnapshot.Empty;

        string targetId = cableOutEndpointId;
        return RunOnMta(() =>
        {
            var allSessionPids = new HashSet<uint>();
            var allOnCablePids = new HashSet<uint>();
            var activeOnCablePids = new HashSet<uint>();
            var allOnRawMicPids = new HashSet<uint>();
            var activeOnRawMicPids = new HashSet<uint>();

            EnumerateCaptureSessions(targetId, allSessionPids, allOnCablePids, activeOnCablePids, allOnRawMicPids, activeOnRawMicPids);

            var filteredApps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (uint pid in activeOnCablePids)
            {
                var info = ClassifyPid(pid);
                if (info.Category != ProcessMicCategory.WindowsSystemOrBuiltIn &&
                    !string.IsNullOrWhiteSpace(info.FriendlyDisplayName))
                {
                    filteredApps.Add(info.FriendlyDisplayName);
                }
            }

            var bypassApps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (uint rawPid in activeOnRawMicPids)
            {
                if (!activeOnCablePids.Contains(rawPid))
                {
                    var info = ClassifyPid(rawPid);
                    if (info.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
                        !string.IsNullOrWhiteSpace(info.FriendlyDisplayName))
                    {
                        bypassApps.Add(info.FriendlyDisplayName);
                    }
                }
            }

            return new AppMicRoutingSnapshot(filteredApps.ToList(), bypassApps.ToList(), 0);
        });
    }

    public void RestoreAllAppsToSystemDefault(string? cableOutEndpointId = null)
    {
        string? targetId = cableOutEndpointId;
        RunOnMta(() =>
        {
            RestoreCoreMta(targetId);
            return true;
        });
    }

    public Task RestoreAllAppsToSystemDefaultAsync(string? cableOutEndpointId = null)
    {
        string? targetId = cableOutEndpointId;
        return Task.Run(() => RestoreCoreMta(targetId));
    }

    private AppMicRoutingSnapshot EnforceCoreMta(string cableOutEndpointId)
    {
        var allSessionPids = new HashSet<uint>();
        var allOnCablePids = new HashSet<uint>();
        var activeOnCablePids = new HashSet<uint>();
        var allOnRawMicPids = new HashSet<uint>();
        var activeOnRawMicPids = new HashSet<uint>();

        EnumerateCaptureSessions(cableOutEndpointId, allSessionPids, allOnCablePids, activeOnCablePids, allOnRawMicPids, activeOnRawMicPids);

        ProcessClassification GetClassification(uint pid)
        {
            lock (_stateLock)
            {
                if (_persistentPidCache.TryGetValue(pid, out var cached))
                    return cached;
            }
            var computed = ClassifyPid(pid);
            lock (_stateLock)
            {
                _persistentPidCache[pid] = computed;
            }
            return computed;
        }

        // Build target PIDs for gentle default-endpoint routing (excluding built-in Windows OS / Settings processes!)
        var targetPids = new HashSet<uint>();
        foreach (uint sPid in allSessionPids)
        {
            if (GetClassification(sPid).Category != ProcessMicCategory.WindowsSystemOrBuiltIn)
                targetPids.Add(sPid);
        }

        long nowSnapTick = Environment.TickCount64;
        if (_lastProactiveSnapshotTick == 0 || nowSnapTick - _lastProactiveSnapshotTick >= 8_400)
        {
            _lastProactiveSnapshotTick = nowSnapTick;
            CollectProactiveVoiceProcessIds(targetPids);
        }

        foreach (uint rawPid in allOnRawMicPids)
        {
            if (GetClassification(rawPid).Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp)
            {
                AddSiblingProcessIds(rawPid, targetPids);
            }
        }

        string swdId = BuildCaptureInterfaceId(cableOutEndpointId);
        var bypassAppNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        long nowTick = Environment.TickCount64;

        using (var policy = PolicyFactoryHandle.TryOpen())
        {
            if (policy != null &&
                NativeMethods.WindowsCreateString(swdId, (uint)swdId.Length, out IntPtr hstring) == 0 &&
                hstring != IntPtr.Zero)
            {
                try
                {
                    bool didForceBounceAny = false;
                    lock (_stateLock)
                    {
                        _scanCounter++;
                        if (_scanCounter % 20 == 0)
                            PruneExitedProcessesLocked();

                        foreach (uint pid in targetPids)
                        {
                            if (pid != 0 && pid != _ownPid &&
                                GetClassification(pid).Category != ProcessMicCategory.WindowsSystemOrBuiltIn &&
                                !policy.IsCaptureBoundToAllRoles(pid, cableOutEndpointId) &&
                                policy.SetCaptureAllRoles(pid, hstring))
                            {
                                _redirectedPids.Add(pid);
                            }
                        }

                        // Clear bypass state if the app switched to virtual cable, closed its raw session,
                        // is not a configurable voice/recording app, or was quiet > 25s
                        foreach (uint trackedPid in _rawBypassState.Keys.ToList())
                        {
                            var info = _rawBypassState[trackedPid];
                            bool notWarnable = GetClassification(trackedPid).Category != ProcessMicCategory.ConfigurableVoiceOrRecordingApp;
                            bool movedToCable = activeOnCablePids.Contains(trackedPid) ||
                                                (allOnCablePids.Contains(trackedPid) && !activeOnRawMicPids.Contains(trackedPid));
                            bool closedRaw = !allOnRawMicPids.Contains(trackedPid);
                            bool expiredSilence = !activeOnRawMicPids.Contains(trackedPid) && (nowTick - info.LastRawActiveTick > 25_000);

                            if (notWarnable || movedToCable || closedRaw || expiredSilence)
                            {
                                _rawBypassState.Remove(trackedPid);
                            }
                        }

                        // Only bounce and track configurable voice/call/recording/game apps (never browsers or Windows Settings!)
                        foreach (uint rawActivePid in activeOnRawMicPids)
                        {
                            if (activeOnCablePids.Contains(rawActivePid))
                                continue;

                            if (GetClassification(rawActivePid).Category != ProcessMicCategory.ConfigurableVoiceOrRecordingApp)
                                continue;

                            int prevAttempts = _rawBypassState.TryGetValue(rawActivePid, out var prev) ? prev.Attempts : 0;
                            int nextAttempts = prevAttempts + 1;
                            _rawBypassState[rawActivePid] = (nextAttempts, nowTick);

                            if (nextAttempts <= 2)
                            {
                                AudioDeviceManager.SetWindowsDefaultDevice(cableOutEndpointId);
                                var group = new HashSet<uint> { rawActivePid };
                                AddSiblingProcessIds(rawActivePid, group);

                                foreach (uint gPid in group)
                                    policy.SetCaptureAllRoles(gPid, IntPtr.Zero);

                                Thread.Sleep(45);

                                foreach (uint gPid in group)
                                {
                                    if (policy.SetCaptureAllRoles(gPid, hstring))
                                        _redirectedPids.Add(gPid);
                                }
                                didForceBounceAny = true;
                            }
                        }
                    }

                    // If we bounced an active configurable voice app on this pass, re-check after 90 ms so even short
                    // Push-To-Talk / VAD utterances immediately surface a bypass warning without waiting 9 seconds!
                    if (didForceBounceAny)
                    {
                        Thread.Sleep(90);
                        var reAll = new HashSet<uint>();
                        var reCableAll = new HashSet<uint>();
                        var reCableActive = new HashSet<uint>();
                        var reRawAll = new HashSet<uint>();
                        var reRawActive = new HashSet<uint>();
                        EnumerateCaptureSessions(cableOutEndpointId, reAll, reCableAll, reCableActive, reRawAll, reRawActive);

                        activeOnCablePids = reCableActive;
                        activeOnRawMicPids = reRawActive;
                        allOnRawMicPids = reRawAll;

                        lock (_stateLock)
                        {
                            foreach (uint stillRawPid in reRawActive)
                            {
                                if (reCableActive.Contains(stillRawPid))
                                {
                                    _rawBypassState.Remove(stillRawPid);
                                    continue;
                                }
                                if (GetClassification(stillRawPid).Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
                                    _rawBypassState.TryGetValue(stillRawPid, out var st))
                                {
                                    _rawBypassState[stillRawPid] = (Math.Max(st.Attempts, 3), Environment.TickCount64);
                                }
                            }
                        }
                    }

                    lock (_stateLock)
                    {
                        foreach (var kv in _rawBypassState)
                        {
                            uint pid = kv.Key;
                            if (kv.Value.Attempts >= 2 &&
                                !activeOnCablePids.Contains(pid) &&
                                (activeOnRawMicPids.Contains(pid) || (allOnRawMicPids.Contains(pid) && nowTick - kv.Value.LastRawActiveTick <= 12_000)))
                            {
                                var cls = GetClassification(pid);
                                if (cls.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
                                    !string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
                                {
                                    bypassAppNames.Add(cls.FriendlyDisplayName);
                                }
                            }
                        }
                    }
                }
                finally
                {
                    NativeMethods.WindowsDeleteString(hstring);
                }
            }
            else
            {
                // Fallback if AudioPolicyConfig factory is unavailable: still report configurable voice apps capturing raw mic
                foreach (uint rawPid in activeOnRawMicPids)
                {
                    if (!activeOnCablePids.Contains(rawPid))
                    {
                        var cls = GetClassification(rawPid);
                        if (cls.Category == ProcessMicCategory.ConfigurableVoiceOrRecordingApp &&
                            !string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
                        {
                            bypassAppNames.Add(cls.FriendlyDisplayName);
                        }
                    }
                }
            }
        }

        var filteredAppNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (uint cablePid in activeOnCablePids)
        {
            var cls = GetClassification(cablePid);
            if (cls.Category != ProcessMicCategory.WindowsSystemOrBuiltIn &&
                !string.IsNullOrWhiteSpace(cls.FriendlyDisplayName))
            {
                filteredAppNames.Add(cls.FriendlyDisplayName);
            }
        }

        int protectedCount;
        lock (_stateLock)
        {
            protectedCount = _redirectedPids.Count;
        }

        return new AppMicRoutingSnapshot(
            filteredAppNames.ToList(),
            bypassAppNames.ToList(),
            protectedCount);
    }

    private void RestoreCoreMta(string? cableOutEndpointId)
    {
        HashSet<uint> redirectedSnapshot;
        lock (_stateLock)
        {
            redirectedSnapshot = new HashSet<uint>(_redirectedPids);
            _redirectedPids.Clear();
            _rawBypassState.Clear();
        }

        var candidates = new HashSet<uint>(redirectedSnapshot);
        var sessionPids = new HashSet<uint>();
        EnumerateCaptureSessions(cableOutEndpointId ?? "", sessionPids, null, null, null, null);
        foreach (uint sPid in sessionPids)
        {
            if (ClassifyPid(sPid).Category != ProcessMicCategory.WindowsSystemOrBuiltIn)
                candidates.Add(sPid);
        }

        CollectProactiveVoiceProcessIds(candidates);

        using var policy = PolicyFactoryHandle.TryOpen();
        if (policy == null)
            return;

        foreach (uint pid in candidates)
        {
            if (pid != 0 && pid != _ownPid &&
                (redirectedSnapshot.Contains(pid) ||
                 (!string.IsNullOrWhiteSpace(cableOutEndpointId) && policy.HasCaptureBindingMatching(pid, cableOutEndpointId))))
            {
                policy.SetCaptureAllRoles(pid, IntPtr.Zero);
            }
        }
    }

    private unsafe void CollectProactiveVoiceProcessIds(HashSet<uint> targetPids)
    {
        IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snap == IntPtr.Zero || snap == INVALID_HANDLE_VALUE)
            return;

        try
        {
            var spanLookup = ProactiveVoiceProcessNameSet.GetAlternateLookup<ReadOnlySpan<char>>();
            PROCESSENTRY32W entry = default;
            entry.dwSize = (uint)sizeof(PROCESSENTRY32W);

            if (!Process32FirstW(snap, ref entry))
                return;

            do
            {
                uint pid = entry.th32ProcessID;
                if (pid != 0 && pid != _ownPid)
                {
                    ReadOnlySpan<char> exeSpan = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry.szExeFile);
                    if (exeSpan.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        exeSpan = exeSpan[..^4];

                    if (!exeSpan.IsEmpty && spanLookup.Contains(exeSpan))
                    {
                        targetPids.Add(pid);
                    }
                }
            }
            while (Process32NextW(snap, ref entry));
        }
        catch
        {
        }
        finally
        {
            CloseHandle(snap);
        }
    }

    private void EnumerateCaptureSessions(
        string cableOutEndpointId,
        HashSet<uint> allSessionPids,
        HashSet<uint>? allOnCablePids,
        HashSet<uint>? activeOnCablePids,
        HashSet<uint>? allOnRawMicPids,
        HashSet<uint>? activeOnRawMicPids)
    {
        Guid clsid = WasapiGuids.CLSID_MMDeviceEnumerator;
        Guid iid = WasapiGuids.IID_IMMDeviceEnumerator;
        if (NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object ppv) != 0 ||
            ppv is not IMMDeviceEnumerator enumerator)
        {
            return;
        }

        try
        {
            if (enumerator.EnumAudioEndpoints(EDataFlow.eCapture, NativeMethods.DEVICE_STATE_ACTIVE, out IMMDeviceCollection devices) != 0 || devices == null)
                return;

            try
            {
                if (devices.GetCount(out uint count) != 0)
                    return;

                Guid iidSessionMgr = WasapiGuids.IID_IAudioSessionManager2;
                for (uint idx = 0; idx < count; idx++)
                {
                    if (devices.Item(idx, out IMMDevice dev) != 0 || dev == null)
                        continue;

                    try
                    {
                        if (dev.GetId(out string devId) != 0 || string.IsNullOrWhiteSpace(devId))
                            continue;

                        string friendly = ReadFriendlyName(dev) ?? "";
                        bool isTargetCable = !string.IsNullOrWhiteSpace(cableOutEndpointId) &&
                                             string.Equals(devId, cableOutEndpointId, StringComparison.OrdinalIgnoreCase);
                        bool isAnyVirtual = isTargetCable ||
                                            VirtualKeywords.Any(k => friendly.Contains(k, StringComparison.OrdinalIgnoreCase));

                        if (dev.Activate(ref iidSessionMgr, NativeMethods.CLSCTX_ALL, IntPtr.Zero, out object mgrObj) != 0 ||
                            mgrObj is not IAudioSessionManager2 sessionMgr)
                        {
                            continue;
                        }

                        try
                        {
                            if (sessionMgr.GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum) != 0 || sessionEnum == null)
                                continue;

                            try
                            {
                                if (sessionEnum.GetCount(out int sessionCount) != 0)
                                    continue;

                                for (int s = 0; s < sessionCount; s++)
                                {
                                    if (sessionEnum.GetSession(s, out IAudioSessionControl sessionCtrl) != 0 || sessionCtrl == null)
                                        continue;

                                    try
                                    {
                                        if (sessionCtrl is not IAudioSessionControl2 sessionCtrl2 ||
                                            sessionCtrl2.GetProcessId(out uint pid) != 0 ||
                                            pid == 0 ||
                                            pid == _ownPid)
                                        {
                                            continue;
                                        }

                                        sessionCtrl2.GetState(out AudioSessionState state);
                                        if (state == AudioSessionState.Expired)
                                            continue;

                                        allSessionPids.Add(pid);
                                        if (isTargetCable || isAnyVirtual)
                                        {
                                            allOnCablePids?.Add(pid);
                                            if (state == AudioSessionState.Active)
                                                activeOnCablePids?.Add(pid);
                                        }
                                        else
                                        {
                                            allOnRawMicPids?.Add(pid);
                                            if (state == AudioSessionState.Active)
                                                activeOnRawMicPids?.Add(pid);
                                        }
                                    }
                                    finally
                                    {
                                        Marshal.ReleaseComObject(sessionCtrl);
                                    }
                                }
                            }
                            finally
                            {
                                Marshal.ReleaseComObject(sessionEnum);
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(sessionMgr);
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(dev);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(devices);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    private static string? ReadFriendlyName(IMMDevice device)
    {
        if (device.OpenPropertyStore(NativeMethods.STGM_READ, out IPropertyStore store) != 0 || store == null)
            return null;

        try
        {
            PropertyKey key = WasapiGuids.PKEY_Device_FriendlyName;
            if (store.GetValue(ref key, out PropVariant pv) == 0)
            {
                try
                {
                    return pv.GetString();
                }
                finally
                {
                    NativeMethods.PropVariantClear(ref pv);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }

        return null;
    }

    private unsafe void AddSiblingProcessIds(uint pid, HashSet<uint> targetSet)
    {
        string? exePath = TryQueryProcessExecutablePath(pid);
        if (string.IsNullOrWhiteSpace(exePath))
            return;

        ReadOnlySpan<char> targetExeName = Path.GetFileName(exePath.AsSpan());
        if (targetExeName.IsEmpty)
            return;

        IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snap == IntPtr.Zero || snap == INVALID_HANDLE_VALUE)
            return;

        try
        {
            PROCESSENTRY32W entry = default;
            entry.dwSize = (uint)sizeof(PROCESSENTRY32W);
            if (!Process32FirstW(snap, ref entry))
                return;

            do
            {
                uint sPid = entry.th32ProcessID;
                if (sPid != 0 && sPid != _ownPid)
                {
                    ReadOnlySpan<char> exeSpan = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry.szExeFile);
                    if (exeSpan.Equals(targetExeName, StringComparison.OrdinalIgnoreCase))
                        targetSet.Add(sPid);
                }
            }
            while (Process32NextW(snap, ref entry));
        }
        catch
        {
        }
        finally
        {
            CloseHandle(snap);
        }
    }

    private void PruneExitedProcessesLocked()
    {
        foreach (uint pid in _redirectedPids.Where(p => !IsProcessAlive(p)).ToList())
        {
            _redirectedPids.Remove(pid);
            _rawBypassState.Remove(pid);
            _persistentPidCache.Remove(pid);
        }
        if (_persistentPidCache.Count > 64)
        {
            foreach (uint pid in _persistentPidCache.Keys.Where(p => !IsProcessAlive(p)).ToList())
                _persistentPidCache.Remove(pid);
        }
    }

    private static bool IsProcessAlive(uint pid)
    {
        IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (hProc != IntPtr.Zero)
        {
            CloseHandle(hProc);
            return true;
        }

        try
        {
            using var proc = Process.GetProcessById((int)pid);
            return !proc.HasExited;
        }
        catch
        {
            return false;
        }
    }

    private static ProcessClassification ClassifyPid(uint pid)
    {
        if (pid == 0)
            return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);

        string? exePath = TryQueryProcessExecutablePath(pid);
        string? rawName = null;

        if (!string.IsNullOrWhiteSpace(exePath))
        {
            try
            {
                rawName = Path.GetFileNameWithoutExtension(exePath);
            }
            catch
            {
            }
        }

        if (string.IsNullOrWhiteSpace(rawName))
        {
            try
            {
                using var proc = Process.GetProcessById((int)pid);
                rawName = proc.ProcessName;
            }
            catch
            {
                return new ProcessClassification(ProcessMicCategory.WindowsSystemOrBuiltIn, null);
            }
        }

        return ClassifyProcess(rawName, exePath);
    }

    private static unsafe string? TryQueryProcessExecutablePath(uint pid)
    {
        if (pid == 0)
            return null;

        IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (hProc == IntPtr.Zero)
            return null;

        try
        {
            char* buffer = stackalloc char[1024];
            uint size = 1024;
            if (QueryFullProcessImageNameW(hProc, 0, buffer, ref size) && size > 0)
                return new string(buffer, 0, (int)size);
            return null;
        }
        catch
        {
            return null;
        }
        finally
        {
            CloseHandle(hProc);
        }
    }

    private static T RunOnMta<T>(Func<T> func)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.MTA)
            return func();

        T? result = default;
        Exception? capturedEx = null;
        var mtaThread = new Thread(() =>
        {
            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                capturedEx = ex;
            }
        })
        {
            Name = "SoloVoice-AudioPolicy-MTA",
            IsBackground = true
        };
        mtaThread.SetApartmentState(ApartmentState.MTA);
        mtaThread.Start();

        if (!mtaThread.Join(2500))
            return result!;

        if (capturedEx != null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(capturedEx).Throw();

        return result!;
    }
}
