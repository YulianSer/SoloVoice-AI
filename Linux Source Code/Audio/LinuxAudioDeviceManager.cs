using System.Diagnostics;
using System.Text;
using SoloVoice.Services;

namespace SoloVoice.Audio;

public sealed class AudioDeviceInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public uint NumericIndex { get; init; }
    public bool IsDefault { get; init; }
    public bool IsVirtualCable { get; init; }
    public bool IsMonitorSource { get; init; }
    public bool IsLikelyWebcamOrPhone { get; init; }

    public override string ToString() => IsDefault
        ? $"{Name} ({Loc.Get("def_tag")})"
        : Name;
}

/// <summary>
/// Manages PipeWire / PulseAudio device enumeration, automatic creation &amp; teardown of the native Linux
/// virtual microphone ("SoloVoice AI Microphone" -> Audio/Source, visible to Discord, Chrome, OBS, and Steam),
/// default microphone switching, and speaker monitor loopback discovery.
/// </summary>
public static class AudioDeviceManager
{
    public const string VirtualSinkName = "solovoice_ai_sink";
    public const string VirtualMicSourceName = "solovoice_ai_mic";
    public const string VirtualMicFriendlyName = "SoloVoice AI Microphone";

    private static readonly object ModuleLock = new();
    private static readonly List<int> LoadedModuleIds = [];

    private static readonly string[] VirtualKeywords =
    [
        "solovoice_ai", "solovoice ai", "null-sink", "remap-source", "virtual", "easyeffects", "noisetorch"
    ];

    private static readonly string[] SecondaryMicKeywords =
    [
        "droidcam", "iriun", "ivcam", "webcam", "camera", "hdmi"
    ];

    public static bool IsPactlAvailable()
    {
        var (ok, _) = RunPactl(["--version"], timeoutMs: 2000);
        return ok;
    }

    public static (bool Success, string Output) RunPactl(IReadOnlyList<string> args, int timeoutMs = 3500)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "pactl",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            // Force deterministic English field headers ("Name:", "Description:", "Source Output #") while keeping UTF-8 device names
            psi.Environment["LC_ALL"] = "C.UTF-8";
            psi.Environment["LANG"] = "C.UTF-8";

            foreach (string arg in args)
                psi.ArgumentList.Add(arg);

            using var proc = Process.Start(psi);
            if (proc == null)
                return (false, "");

            string stdout = proc.StandardOutput.ReadToEnd();
            if (!proc.WaitForExit(timeoutMs))
            {
                try { proc.Kill(); } catch { }
                return (false, "");
            }

            return (proc.ExitCode == 0, stdout);
        }
        catch
        {
            return (false, "");
        }
    }

    public static string? GetDefaultSourceName()
    {
        var (ok, stdout) = RunPactl(["get-default-source"]);
        if (ok && !string.IsNullOrWhiteSpace(stdout))
            return stdout.Trim();

        var (okInfo, infoTxt) = RunPactl(["info"]);
        if (okInfo)
        {
            foreach (string line in infoTxt.Split('\n'))
            {
                if (line.StartsWith("Default Source:", StringComparison.OrdinalIgnoreCase))
                    return line["Default Source:".Length..].Trim();
            }
        }
        return null;
    }

    public static string? GetDefaultSinkName()
    {
        var (ok, stdout) = RunPactl(["get-default-sink"]);
        if (ok && !string.IsNullOrWhiteSpace(stdout))
            return stdout.Trim();

        var (okInfo, infoTxt) = RunPactl(["info"]);
        if (okInfo)
        {
            foreach (string line in infoTxt.Split('\n'))
            {
                if (line.StartsWith("Default Sink:", StringComparison.OrdinalIgnoreCase))
                    return line["Default Sink:".Length..].Trim();
            }
        }
        return null;
    }

    public static List<AudioDeviceInfo> GetCaptureDevices()
    {
        string? defaultSource = GetDefaultSourceName();
        var (ok, text) = RunPactl(["list", "sources"]);
        if (!ok || string.IsNullOrWhiteSpace(text))
            return [];

        return ParseEndpointBlocks(text, "Source #", defaultSource, isCapture: true);
    }

    public static List<AudioDeviceInfo> GetRenderDevices()
    {
        string? defaultSink = GetDefaultSinkName();
        var (ok, text) = RunPactl(["list", "sinks"]);
        if (!ok || string.IsNullOrWhiteSpace(text))
            return [];

        return ParseEndpointBlocks(text, "Sink #", defaultSink, isCapture: false);
    }

    private static List<AudioDeviceInfo> ParseEndpointBlocks(
        string rawText,
        string headerPrefix,
        string? defaultName,
        bool isCapture)
    {
        var list = new List<AudioDeviceInfo>();
        string[] lines = rawText.Replace("\r\n", "\n").Split('\n');

        uint curIndex = 0;
        string? curId = null;
        string? curDesc = null;
        string? monitorOfSink = null;
        bool inBlock = false;

        void FlushCurrent()
        {
            if (!inBlock || string.IsNullOrWhiteSpace(curId))
                return;

            bool isMonitor = !string.IsNullOrWhiteSpace(monitorOfSink)
                             || curId.EndsWith(".monitor", StringComparison.OrdinalIgnoreCase);

            // Exclude pure playback .monitor sources from microphone dropdowns (handled separately for AEC loopback)
            if (isCapture && isMonitor)
                return;

            string friendly = string.IsNullOrWhiteSpace(curDesc) ? curId : curDesc!;
            string combinedLower = $"{curId} {friendly}".ToLowerInvariant();

            bool isOwnVirtual = string.Equals(curId, VirtualSinkName, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(curId, VirtualMicSourceName, StringComparison.OrdinalIgnoreCase);
            bool isVirtual = isOwnVirtual || VirtualKeywords.Any(k => combinedLower.Contains(k));
            bool isSecondary = SecondaryMicKeywords.Any(k => combinedLower.Contains(k));

            if (string.Equals(curId, VirtualSinkName, StringComparison.OrdinalIgnoreCase))
                friendly = VirtualMicFriendlyName;

            list.Add(new AudioDeviceInfo
            {
                Id = curId,
                Name = friendly,
                NumericIndex = curIndex,
                IsDefault = !string.IsNullOrWhiteSpace(defaultName) &&
                            string.Equals(curId, defaultName, StringComparison.OrdinalIgnoreCase),
                IsVirtualCable = isVirtual,
                IsMonitorSource = isMonitor,
                IsLikelyWebcamOrPhone = isSecondary
            });
        }

        foreach (string rawLine in lines)
        {
            if (rawLine.StartsWith(headerPrefix, StringComparison.Ordinal))
            {
                FlushCurrent();
                inBlock = true;
                curId = null;
                curDesc = null;
                monitorOfSink = null;
                uint.TryParse(rawLine[headerPrefix.Length..].Trim(), out curIndex);
                continue;
            }

            if (!inBlock)
                continue;

            string trimmed = rawLine.Trim();
            if (trimmed.StartsWith("Name:", StringComparison.Ordinal))
            {
                curId = trimmed["Name:".Length..].Trim();
            }
            else if (trimmed.StartsWith("Description:", StringComparison.Ordinal))
            {
                curDesc = trimmed["Description:".Length..].Trim();
            }
            else if (trimmed.StartsWith("Monitor of Sink:", StringComparison.Ordinal))
            {
                string val = trimmed["Monitor of Sink:".Length..].Trim();
                if (!string.Equals(val, "n/a", StringComparison.OrdinalIgnoreCase))
                    monitorOfSink = val;
            }
        }

        FlushCurrent();
        return list;
    }

    public static AudioDeviceInfo? SelectBestInputMicrophone(IReadOnlyList<AudioDeviceInfo> captureDevices, string? preferredId)
    {
        if (!string.IsNullOrWhiteSpace(preferredId))
        {
            var exact = captureDevices.FirstOrDefault(d => d.Id == preferredId && !d.IsVirtualCable && !d.IsMonitorSource);
            if (exact != null) return exact;
        }

        var defaultReal = captureDevices.FirstOrDefault(d => d.IsDefault && !d.IsVirtualCable && !d.IsMonitorSource && !d.IsLikelyWebcamOrPhone);
        if (defaultReal != null) return defaultReal;

        var anyReal = captureDevices.FirstOrDefault(d => !d.IsVirtualCable && !d.IsMonitorSource && !d.IsLikelyWebcamOrPhone);
        if (anyReal != null) return anyReal;

        return captureDevices.FirstOrDefault(d => !d.IsVirtualCable && !d.IsMonitorSource);
    }

    public static AudioDeviceInfo? SelectBestVirtualCableOutput(IReadOnlyList<AudioDeviceInfo> renderDevices, string? preferredId)
    {
        var ownSink = renderDevices.FirstOrDefault(d => string.Equals(d.Id, VirtualSinkName, StringComparison.OrdinalIgnoreCase));
        if (ownSink != null)
            return ownSink;

        if (!string.IsNullOrWhiteSpace(preferredId))
        {
            var exact = renderDevices.FirstOrDefault(d => d.Id == preferredId && d.IsVirtualCable);
            if (exact != null) return exact;
        }

        return renderDevices.FirstOrDefault(d => d.IsVirtualCable);
    }

    public static AudioDeviceInfo? FindVirtualCableCaptureEndpoint(IReadOnlyList<AudioDeviceInfo> captureDevices)
    {
        return captureDevices.FirstOrDefault(d => string.Equals(d.Id, VirtualMicSourceName, StringComparison.OrdinalIgnoreCase))
               ?? captureDevices.FirstOrDefault(d => d.IsVirtualCable);
    }

    public static AudioDeviceInfo? GetDefaultHeadphones(IReadOnlyList<AudioDeviceInfo> renderDevices)
    {
        return renderDevices.FirstOrDefault(d => d.IsDefault && !d.IsVirtualCable)
               ?? renderDevices.FirstOrDefault(d => !d.IsVirtualCable);
    }

    /// <summary>
    /// Creates the native PipeWire / PulseAudio virtual microphone ("SoloVoice AI Microphone") on demand
    /// without root privileges or kernel drivers, while preserving the user's real default speaker output.
    /// </summary>
    public static bool EnsureVirtualMicrophoneCreated(out string diagnostic)
    {
        lock (ModuleLock)
        {
            var preRenders = GetRenderDevices();
            var realSpeakers = GetDefaultHeadphones(preRenders);

            bool sinkExists = preRenders.Any(d => string.Equals(d.Id, VirtualSinkName, StringComparison.OrdinalIgnoreCase));
            if (!sinkExists)
            {
                var (okSink, modSinkOut) = RunPactl([
                    "load-module",
                    "module-null-sink",
                    $"sink_name={VirtualSinkName}",
                    "rate=48000",
                    "channels=1",
                    "sink_properties=device.description=\"SoloVoice AI Internal Bus\""
                ]);

                if (!okSink)
                {
                    diagnostic = "Failed to load PipeWire/PulseAudio module-null-sink.";
                    return false;
                }

                if (int.TryParse(modSinkOut.Trim(), out int sinkModId))
                    LoadedModuleIds.Add(sinkModId);
            }

            var preCaptures = GetCaptureDevices();
            bool micExists = preCaptures.Any(d => string.Equals(d.Id, VirtualMicSourceName, StringComparison.OrdinalIgnoreCase));
            if (!micExists)
            {
                var (okMic, modMicOut) = RunPactl([
                    "load-module",
                    "module-remap-source",
                    $"master={VirtualSinkName}.monitor",
                    $"source_name={VirtualMicSourceName}",
                    "channels=1",
                    "master_channel_map=mono",
                    "channel_map=mono",
                    "remix=no",
                    "source_properties=device.description=\"SoloVoice AI Microphone\" device.class=\"sound\" device.icon_name=\"audio-input-microphone\""
                ]);

                if (!okMic)
                {
                    // Fallback for minimal PipeWire setups using module-virtual-source
                    (okMic, modMicOut) = RunPactl([
                        "load-module",
                        "module-virtual-source",
                        $"source_name={VirtualMicSourceName}",
                        $"master={VirtualSinkName}.monitor",
                        "source_properties=device.description=\"SoloVoice AI Microphone\" device.icon_name=\"audio-input-microphone\""
                    ]);
                }

                if (okMic && int.TryParse(modMicOut.Trim(), out int micModId))
                    LoadedModuleIds.Add(micModId);
            }

            // Ensure Linux never switched playback output away from the user's real headphones/speakers
            if (realSpeakers != null)
            {
                string? curDefSink = GetDefaultSinkName();
                if (string.Equals(curDefSink, VirtualSinkName, StringComparison.OrdinalIgnoreCase))
                    SetDefaultSink(realSpeakers.Id);
            }

            bool verified = GetRenderDevices().Any(d => string.Equals(d.Id, VirtualSinkName, StringComparison.OrdinalIgnoreCase));
            diagnostic = verified
                ? $"Virtual Mic Ready ({VirtualMicSourceName} -> {VirtualMicFriendlyName})"
                : "Virtual sink verification failed.";
            return verified;
        }
    }

    public static bool SetDefaultSource(string? sourceName)
    {
        if (string.IsNullOrWhiteSpace(sourceName))
            return false;
        var (ok, _) = RunPactl(["set-default-source", sourceName]);
        return ok;
    }

    public static bool SetDefaultSink(string? sinkName)
    {
        if (string.IsNullOrWhiteSpace(sinkName))
            return false;
        var (ok, _) = RunPactl(["set-default-sink", sinkName]);
        return ok;
    }

    /// <summary>
    /// Restores the user's real physical microphone as default and unloads SoloVoice AI's virtual PipeWire/PulseAudio modules
    /// so no orphaned virtual devices remain in Linux Sound Settings after exit.
    /// </summary>
    public static void TeardownVirtualMicrophone(string? preferredRealMicId)
    {
        lock (ModuleLock)
        {
            try
            {
                var captures = GetCaptureDevices();
                var renders = GetRenderDevices();

                var realMic = SelectBestInputMicrophone(captures, preferredRealMicId);
                if (realMic != null)
                    SetDefaultSource(realMic.Id);

                var realSpeakers = GetDefaultHeadphones(renders);
                if (realSpeakers != null && string.Equals(GetDefaultSinkName(), VirtualSinkName, StringComparison.OrdinalIgnoreCase))
                    SetDefaultSink(realSpeakers.Id);

                // Unload in reverse order (remap-source first, then null-sink)
                for (int i = LoadedModuleIds.Count - 1; i >= 0; i--)
                {
                    RunPactl(["unload-module", LoadedModuleIds[i].ToString()]);
                }
                LoadedModuleIds.Clear();

                // Also clean up any SoloVoice modules from an earlier session by scanning `pactl list short modules`
                var (okMods, modsOut) = RunPactl(["list", "short", "modules"]);
                if (okMods && !string.IsNullOrWhiteSpace(modsOut))
                {
                    var matchingIds = new List<int>();
                    foreach (string line in modsOut.Split('\n'))
                    {
                        if (line.Contains(VirtualMicSourceName, StringComparison.OrdinalIgnoreCase) ||
                            line.Contains(VirtualSinkName, StringComparison.OrdinalIgnoreCase))
                        {
                            string[] parts = line.Split('\t', ' ');
                            if (parts.Length > 0 && int.TryParse(parts[0].Trim(), out int id))
                                matchingIds.Add(id);
                        }
                    }

                    matchingIds.Reverse();
                    foreach (int id in matchingIds)
                        RunPactl(["unload-module", id.ToString()]);
                }
            }
            catch { }
        }
    }
}
