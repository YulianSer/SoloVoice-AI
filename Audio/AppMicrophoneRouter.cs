using System.Diagnostics;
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
/// Automatically binds Discord, games, browsers, and voice apps to CABLE Output across Console,
/// Multimedia, and Communications roles, detects apps bypassing the virtual cable directly,
/// and restores system defaults cleanly on exit.
/// </summary>
public sealed class AppMicrophoneRouter
{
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

    private const string DevInterfaceAudioCapture = "{2eef81be-33fa-4800-9670-1cd474972c3f}";

    private static readonly string[] ProactiveVoiceProcessNames =
    [
        "Discord", "Telegram", "Teams", "ms-teams", "Zoom", "Skype", "Slack",
        "Viber", "WhatsApp", "steam", "steamwebhelper", "cs2", "dota2"
    ];

    private static readonly string[] VirtualKeywords =
    [
        "cable", "vb-audio", "voicemeeter", "virtual", "vac ", "line 1", "steam streaming", "sonar"
    ];

    private readonly uint _ownPid = (uint)Environment.ProcessId;
    private readonly object _stateLock = new();
    private readonly HashSet<uint> _redirectedPids = [];
    private readonly Dictionary<uint, (int Attempts, long LastRawActiveTick)> _rawBypassState = [];
    private int _scanCounter;

    public static string BuildCaptureInterfaceId(string endpointId) =>
        $@"\\?\SWD#MMDEVAPI#{endpointId}#{DevInterfaceAudioCapture}";

    public static bool IsAudioPolicySupported() =>
        RunOnMta(() =>
        {
            using var handle = PolicyFactoryHandle.TryOpen();
            return handle != null;
        });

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
                string? name = TryGetFriendlyProcessName(pid);
                if (!string.IsNullOrWhiteSpace(name))
                    filteredApps.Add(name);
            }

            var bypassApps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (uint rawPid in activeOnRawMicPids)
            {
                if (!activeOnCablePids.Contains(rawPid))
                {
                    string? name = TryGetFriendlyProcessName(rawPid);
                    if (!string.IsNullOrWhiteSpace(name))
                        bypassApps.Add(name);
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

    private AppMicRoutingSnapshot EnforceCoreMta(string cableOutEndpointId)
    {
        var allSessionPids = new HashSet<uint>();
        var allOnCablePids = new HashSet<uint>();
        var activeOnCablePids = new HashSet<uint>();
        var allOnRawMicPids = new HashSet<uint>();
        var activeOnRawMicPids = new HashSet<uint>();

        EnumerateCaptureSessions(cableOutEndpointId, allSessionPids, allOnCablePids, activeOnCablePids, allOnRawMicPids, activeOnRawMicPids);

        var targetPids = new HashSet<uint>(allSessionPids);
        foreach (string procName in ProactiveVoiceProcessNames)
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName(procName))
                {
                    try
                    {
                        uint pid = (uint)proc.Id;
                        if (pid != 0 && pid != _ownPid)
                            targetPids.Add(pid);
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }
            }
            catch { }
        }

        foreach (uint rawPid in allOnRawMicPids)
        {
            AddSiblingProcessIds(rawPid, targetPids);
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
                                !policy.IsCaptureBoundToAllRoles(pid, cableOutEndpointId) &&
                                policy.SetCaptureAllRoles(pid, hstring))
                            {
                                _redirectedPids.Add(pid);
                            }
                        }

                        // Clear bypass state ONLY if the app switched to virtual cable, closed its raw session, or was quiet > 25s
                        foreach (uint trackedPid in _rawBypassState.Keys.ToList())
                        {
                            var info = _rawBypassState[trackedPid];
                            bool movedToCable = activeOnCablePids.Contains(trackedPid) ||
                                                (allOnCablePids.Contains(trackedPid) && !activeOnRawMicPids.Contains(trackedPid));
                            bool closedRaw = !allOnRawMicPids.Contains(trackedPid);
                            bool expiredSilence = !activeOnRawMicPids.Contains(trackedPid) && (nowTick - info.LastRawActiveTick > 25_000);

                            if (movedToCable || closedRaw || expiredSilence)
                            {
                                _rawBypassState.Remove(trackedPid);
                            }
                        }

                        foreach (uint rawActivePid in activeOnRawMicPids)
                        {
                            if (activeOnCablePids.Contains(rawActivePid))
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

                    // If we bounced an active raw-mic session on this pass, re-check after 90 ms so even short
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
                                if (_rawBypassState.TryGetValue(stillRawPid, out var st))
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
                                string? appName = TryGetFriendlyProcessName(pid);
                                if (!string.IsNullOrWhiteSpace(appName))
                                    bypassAppNames.Add(appName);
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
                // Fallback if AudioPolicyConfig factory is unavailable: still report apps actively capturing raw mic
                foreach (uint rawPid in activeOnRawMicPids)
                {
                    if (!activeOnCablePids.Contains(rawPid))
                    {
                        string? appName = TryGetFriendlyProcessName(rawPid);
                        if (!string.IsNullOrWhiteSpace(appName))
                            bypassAppNames.Add(appName);
                    }
                }
            }
        }

        var filteredAppNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (uint cablePid in activeOnCablePids)
        {
            string? appName = TryGetFriendlyProcessName(cablePid);
            if (!string.IsNullOrWhiteSpace(appName))
                filteredAppNames.Add(appName);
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
        EnumerateCaptureSessions(cableOutEndpointId ?? "", candidates, null, null, null, null);

        foreach (string procName in ProactiveVoiceProcessNames)
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName(procName))
                {
                    try
                    {
                        if (proc.Id > 0 && proc.Id != (int)_ownPid)
                            candidates.Add((uint)proc.Id);
                    }
                    catch { }
                    finally { proc.Dispose(); }
                }
            }
            catch { }
        }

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

    private void AddSiblingProcessIds(uint pid, HashSet<uint> targetSet)
    {
        try
        {
            using var proc = Process.GetProcessById((int)pid);
            string name = proc.ProcessName;
            if (string.IsNullOrWhiteSpace(name))
                return;

            foreach (var sib in Process.GetProcessesByName(name))
            {
                try
                {
                    uint sPid = (uint)sib.Id;
                    if (sPid != 0 && sPid != _ownPid)
                        targetSet.Add(sPid);
                }
                catch { }
                finally { sib.Dispose(); }
            }
        }
        catch { }
    }

    private void PruneExitedProcessesLocked()
    {
        foreach (uint pid in _redirectedPids.Where(p => !IsProcessAlive(p)).ToList())
        {
            _redirectedPids.Remove(pid);
            _rawBypassState.Remove(pid);
        }
    }

    private static bool IsProcessAlive(uint pid)
    {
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

    private static string? TryGetFriendlyProcessName(uint pid)
    {
        try
        {
            using var proc = Process.GetProcessById((int)pid);
            string rawName = proc.ProcessName;
            if (string.IsNullOrWhiteSpace(rawName))
                return null;

            return rawName.ToLowerInvariant() switch
            {
                "discord" => "Discord",
                "telegram" => "Telegram",
                "teams" or "ms-teams" => "Teams",
                "zoom" => "Zoom",
                "chrome" => "Chrome",
                "msedge" => "Edge",
                "firefox" => "Firefox",
                "obs64" or "obs32" => "OBS",
                "steam" or "steamwebhelper" => "Steam",
                "cs2" => "CS2",
                "dota2" => "Dota 2",
                _ => rawName
            };
        }
        catch
        {
            return null;
        }
    }

    private static T RunOnMta<T>(Func<T> func)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.MTA)
            return func();

        return Task.Run(func).GetAwaiter().GetResult();
    }
}
