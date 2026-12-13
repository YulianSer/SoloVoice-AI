using System.Runtime.InteropServices;

namespace SoloVoice.Audio;

public sealed class AudioDeviceInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public bool IsDefault { get; init; }
    public bool IsVirtualCable { get; init; }
    public bool IsLikelyWebcamOrPhone { get; init; }

    public override string ToString() => IsDefault
        ? $"{Name} ({SoloVoice.Services.Loc.Get("def_tag")})"
        : Name;
}

public static class AudioDeviceManager
{
    private static readonly string[] VirtualKeywords =
    [
        "cable", "vb-audio", "voicemeeter", "virtual", "vac ", "line 1", "steam streaming", "sonar"
    ];

    private static readonly string[] SecondaryMicKeywords =
    [
        "droidcam", "iriun", "ivcam", "stereomix", "стерео микшер", "stereo mix"
    ];

    public static List<AudioDeviceInfo> GetCaptureDevices() => EnumerateDevices(EDataFlow.eCapture);

    public static List<AudioDeviceInfo> GetRenderDevices() => EnumerateDevices(EDataFlow.eRender);

    public static AudioDeviceInfo? SelectBestInputMicrophone(IReadOnlyList<AudioDeviceInfo> captureDevices, string? preferredId)
    {
        if (!string.IsNullOrWhiteSpace(preferredId))
        {
            var exact = captureDevices.FirstOrDefault(d => d.Id == preferredId && !d.IsVirtualCable);
            if (exact != null) return exact;
        }

        // Explicitly prioritize Fifine AM8 first, then any Fifine microphone!
        var fifineAm8 = captureDevices.FirstOrDefault(d =>
            !d.IsVirtualCable &&
            d.Name.Contains("AM8", StringComparison.OrdinalIgnoreCase));
        if (fifineAm8 != null) return fifineAm8;

        var anyFifine = captureDevices.FirstOrDefault(d =>
            !d.IsVirtualCable &&
            d.Name.Contains("fifine", StringComparison.OrdinalIgnoreCase));
        if (anyFifine != null) return anyFifine;

        // Next prefer real hardware mic that isn't a virtual cable or phone webcam app
        var defaultReal = captureDevices.FirstOrDefault(d => d.IsDefault && !d.IsVirtualCable && !d.IsLikelyWebcamOrPhone);
        if (defaultReal != null) return defaultReal;

        var anyReal = captureDevices.FirstOrDefault(d => !d.IsVirtualCable && !d.IsLikelyWebcamOrPhone);
        if (anyReal != null) return anyReal;

        return captureDevices.FirstOrDefault(d => !d.IsVirtualCable);
    }

    public static AudioDeviceInfo? FindVirtualCableCaptureEndpoint(IReadOnlyList<AudioDeviceInfo> captureDevices)
    {
        return captureDevices.FirstOrDefault(d =>
                   d.Name.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase) ||
                   d.Name.Contains("VB-Audio Virtual", StringComparison.OrdinalIgnoreCase))
               ?? captureDevices.FirstOrDefault(d => d.IsVirtualCable);
    }

    /// <summary>
    /// Sets a device as the Windows Default Audio Endpoint across Console, Multimedia, and Communications roles.
    /// </summary>
    public static bool SetWindowsDefaultDevice(string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return false;

        try
        {
            Guid clsid = WasapiGuids.CLSID_PolicyConfigClient;
            Guid iid = WasapiGuids.IID_IPolicyConfig;
            int hr = NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object obj);
            if (hr != 0 || obj is not IPolicyConfig policy)
                return false;

            try
            {
                int r1 = policy.SetDefaultEndpoint(deviceId, ERole.eConsole);
                int r2 = policy.SetDefaultEndpoint(deviceId, ERole.eMultimedia);
                int r3 = policy.SetDefaultEndpoint(deviceId, ERole.eCommunications);
                return r1 == 0 && r2 == 0 && r3 == 0;
            }
            finally
            {
                Marshal.ReleaseComObject(policy);
            }
        }
        catch
        {
            return false;
        }
    }

    internal static string? GetDefaultDeviceId(EDataFlow flow, ERole role)
    {
        try
        {
            Guid clsid = WasapiGuids.CLSID_MMDeviceEnumerator;
            Guid iid = WasapiGuids.IID_IMMDeviceEnumerator;
            int hr = NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object enumObj);
            if (hr != 0 || enumObj is not IMMDeviceEnumerator enumerator)
                return null;

            try
            {
                if (enumerator.GetDefaultAudioEndpoint(flow, role, out IMMDevice dev) == 0 && dev != null)
                {
                    try
                    {
                        if (dev.GetId(out string id) == 0)
                            return id;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(dev);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch { }

        return null;
    }

    internal static bool IsDeviceDefaultForAllRoles(EDataFlow flow, string? expectedDeviceId)
    {
        if (string.IsNullOrWhiteSpace(expectedDeviceId))
            return false;

        string? consoleId = GetDefaultDeviceId(flow, ERole.eConsole);
        string? mediaId = GetDefaultDeviceId(flow, ERole.eMultimedia);
        string? commId = GetDefaultDeviceId(flow, ERole.eCommunications);

        return string.Equals(consoleId, expectedDeviceId, StringComparison.OrdinalIgnoreCase)
               && string.Equals(mediaId, expectedDeviceId, StringComparison.OrdinalIgnoreCase)
               && string.Equals(commId, expectedDeviceId, StringComparison.OrdinalIgnoreCase);
    }

    public static AudioDeviceInfo? SelectBestVirtualCableOutput(IReadOnlyList<AudioDeviceInfo> renderDevices, string? preferredId)
    {
        if (!string.IsNullOrWhiteSpace(preferredId))
        {
            var exact = renderDevices.FirstOrDefault(d => d.Id == preferredId && !d.Name.Contains("16ch", StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;
        }

        // Explicitly prefer standard 2ch "CABLE Input" over "CABLE In 16ch"
        var vbCableStandard = renderDevices.FirstOrDefault(d =>
            d.Name.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase));
        if (vbCableStandard != null) return vbCableStandard;

        var non16ChVirtual = renderDevices.FirstOrDefault(d =>
            d.IsVirtualCable && !d.Name.Contains("16ch", StringComparison.OrdinalIgnoreCase));
        if (non16ChVirtual != null) return non16ChVirtual;

        return renderDevices.FirstOrDefault(d => d.IsVirtualCable);
    }

    public static AudioDeviceInfo? GetDefaultHeadphones(IReadOnlyList<AudioDeviceInfo> renderDevices)
    {
        return renderDevices.FirstOrDefault(d => d.IsDefault && !d.IsVirtualCable)
               ?? renderDevices.FirstOrDefault(d => !d.IsVirtualCable)
               ?? renderDevices.FirstOrDefault();
    }

    private static List<AudioDeviceInfo> EnumerateDevices(EDataFlow flow)
    {
        var list = new List<AudioDeviceInfo>();
        Guid clsid = WasapiGuids.CLSID_MMDeviceEnumerator;
        Guid iid = WasapiGuids.IID_IMMDeviceEnumerator;

        int hr = NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object enumObj);
        if (hr != 0 || enumObj is not IMMDeviceEnumerator enumerator)
            return list;

        string? defaultId = null;
        if (enumerator.GetDefaultAudioEndpoint(flow, ERole.eConsole, out IMMDevice defConsole) == 0 && defConsole != null)
        {
            if (defConsole.GetId(out string id) == 0)
                defaultId = id;
            Marshal.ReleaseComObject(defConsole);
        }
        else if (enumerator.GetDefaultAudioEndpoint(flow, ERole.eCommunications, out IMMDevice defComm) == 0 && defComm != null)
        {
            if (defComm.GetId(out string id) == 0)
                defaultId = id;
            Marshal.ReleaseComObject(defComm);
        }

        if (enumerator.EnumAudioEndpoints(flow, NativeMethods.DEVICE_STATE_ACTIVE, out IMMDeviceCollection collection) == 0 && collection != null)
        {
            if (collection.GetCount(out uint count) == 0)
            {
                for (uint i = 0; i < count; i++)
                {
                    if (collection.Item(i, out IMMDevice dev) == 0 && dev != null)
                    {
                        try
                        {
                            if (dev.GetId(out string id) == 0)
                            {
                                string name = GetFriendlyName(dev) ?? $"Аудиоустройство {i + 1}";
                                string lower = name.ToLowerInvariant();
                                bool isVirtual = VirtualKeywords.Any(k => lower.Contains(k));
                                bool isSecondary = SecondaryMicKeywords.Any(k => lower.Contains(k));

                                list.Add(new AudioDeviceInfo
                                {
                                    Id = id,
                                    Name = name,
                                    IsDefault = string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase),
                                    IsVirtualCable = isVirtual,
                                    IsLikelyWebcamOrPhone = isSecondary
                                });
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(dev);
                        }
                    }
                }
            }
            Marshal.ReleaseComObject(collection);
        }

        Marshal.ReleaseComObject(enumerator);
        return list;
    }

    private static string? GetFriendlyName(IMMDevice device)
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

    internal static IMMDevice? GetNativeDeviceById(string deviceId)
    {
        Guid clsid = WasapiGuids.CLSID_MMDeviceEnumerator;
        Guid iid = WasapiGuids.IID_IMMDeviceEnumerator;
        int hr = NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object enumObj);
        if (hr != 0 || enumObj is not IMMDeviceEnumerator enumerator)
            return null;

        try
        {
            if (enumerator.GetDevice(deviceId, out IMMDevice dev) == 0)
                return dev;
            return null;
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }
}

/// <summary>
/// Listens for real-time WASAPI audio endpoint hotplug, state transitions, and default endpoint changes.
/// Used to recover from late USB/VB-Cable initialization during Windows autostart and USB mic reconnects.
/// </summary>
public sealed class AudioEndpointWatcher : IMMNotificationClient, IDisposable
{
    private IMMDeviceEnumerator? _enumerator;
    private bool _registered;
    private bool _disposed;

    public event Action? DevicesChanged;
    public event Action<string?>? DefaultCaptureDeviceChanged;
    public event Action<string?>? DefaultRenderDeviceChanged;

    public AudioEndpointWatcher()
    {
        try
        {
            Guid clsid = WasapiGuids.CLSID_MMDeviceEnumerator;
            Guid iid = WasapiGuids.IID_IMMDeviceEnumerator;
            int hr = NativeMethods.CoCreateInstance(ref clsid, IntPtr.Zero, NativeMethods.CLSCTX_ALL, ref iid, out object enumObj);
            if (hr == 0 && enumObj is IMMDeviceEnumerator enumerator)
            {
                _enumerator = enumerator;
                if (_enumerator.RegisterEndpointNotificationCallback(this) == 0)
                {
                    _registered = true;
                }
            }
        }
        catch
        {
            _registered = false;
        }
    }

    public bool IsRegistered => _registered;

    int IMMNotificationClient.OnDeviceStateChanged(string pwstrDeviceId, uint dwNewState)
    {
        try { DevicesChanged?.Invoke(); } catch { }
        return 0;
    }

    int IMMNotificationClient.OnDeviceAdded(string pwstrDeviceId)
    {
        try { DevicesChanged?.Invoke(); } catch { }
        return 0;
    }

    int IMMNotificationClient.OnDeviceRemoved(string pwstrDeviceId)
    {
        try { DevicesChanged?.Invoke(); } catch { }
        return 0;
    }

    int IMMNotificationClient.OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? pwstrDefaultDeviceId)
    {
        try
        {
            if (flow == EDataFlow.eCapture)
                DefaultCaptureDeviceChanged?.Invoke(pwstrDefaultDeviceId);
            else if (flow == EDataFlow.eRender)
                DefaultRenderDeviceChanged?.Invoke(pwstrDefaultDeviceId);
        }
        catch { }
        return 0;
    }

    int IMMNotificationClient.OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) => 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_enumerator != null)
        {
            if (_registered)
            {
                try { _enumerator.UnregisterEndpointNotificationCallback(this); } catch { }
                _registered = false;
            }
            try { Marshal.ReleaseComObject(_enumerator); } catch { }
            _enumerator = null;
        }
    }
}
