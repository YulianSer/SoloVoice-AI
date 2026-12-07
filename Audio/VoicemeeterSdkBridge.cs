using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using SoloVoice.Dsp;
using SoloVoice.Services;

namespace SoloVoice.Audio;

/// <summary>
/// Clean, zero-bundled-binary C# client for VB-Audio's Voicemeeter Remote Audio Callback API
/// (specification: https://github.com/vburel2018/Voicemeeter-SDK by Vincent Burel / VB-Audio Software).
/// Dynamically loads VoicemeeterRemote64.dll from the user's installed Voicemeeter directory and
/// processes the selected microphone strip directly inside Voicemeeter's real-time audio engine.
/// </summary>
public sealed unsafe class VoicemeeterSdkBridge : IDisposable
{
    private const string UninstallSubKey64 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\VB:Voicemeeter {17359A74-1236-5467}";
    private const string UninstallSubKey32 = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VB:Voicemeeter {17359A74-1236-5467}";

    private const int VBVMR_AUDIOCALLBACK_IN = 0x00000001;
    private const int VBVMR_CBCOMMAND_STARTING = 1;
    private const int VBVMR_CBCOMMAND_ENDING = 2;
    private const int VBVMR_CBCOMMAND_CHANGE = 3;
    private const int VBVMR_CBCOMMAND_BUFFER_IN = 10;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnLogin();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnLogout();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnRunVoicemeeter(int vType);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnGetVoicemeeterType(out int pType);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnIsParametersDirty();

    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    private delegate int FnGetParameterFloat([MarshalAs(UnmanagedType.LPStr)] string paramName, out float value);

    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    private delegate int FnSetParameterFloat([MarshalAs(UnmanagedType.LPStr)] string paramName, float value);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnAudioCallback(IntPtr lpUser, int nCommand, IntPtr lpData, int nnn);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnAudioCallbackRegister(int mode, FnAudioCallback pCallback, IntPtr lpUser, byte[] szClientName);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnAudioCallbackStart();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnAudioCallbackStop();

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FnAudioCallbackUnregister();

    private IntPtr _dllHandle;
    private FnLogin? _login;
    private FnLogout? _logout;
    private FnRunVoicemeeter? _runVm;
    private FnGetVoicemeeterType? _getVmType;
    private FnIsParametersDirty? _isDirty;
    private FnGetParameterFloat? _getParamFloat;
    private FnSetParameterFloat? _setParamFloat;
    private FnAudioCallbackRegister? _cbRegister;
    private FnAudioCallbackStart? _cbStart;
    private FnAudioCallbackStop? _cbStop;
    private FnAudioCallbackUnregister? _cbUnregister;

    // Pinned delegate reference so GC never collects it while Voicemeeter calls into us
    private readonly FnAudioCallback _pinnedCallback;

    private VoiceIsolationProcessor? _processor;
    private Action<ReadOnlySpan<float>>? _monitorSink48k;
    private volatile int _stripNumber = 1;
    private volatile bool _isActive;
    private bool _loggedIn;
    private bool _callbackRegistered;
    private int _enabledInsertChLeft = -1;
    private float _prevInsertLeft;
    private float _prevInsertRight;

    // Pre-allocated real-time audio buffers (zero GC allocations on audio callback thread!)
    private readonly float[] _monoIn = new float[8192];
    private readonly float[] _monoOut = new float[8192];
    private readonly float[] _buf48In = new float[16384];
    private readonly float[] _buf48Out = new float[16384];

    private readonly int _cpuCores = Math.Max(1, Environment.ProcessorCount);
    private long _windowStartStamp = Stopwatch.GetTimestamp();
    private long _dspTicksAccum;
    private float _measuredCpuPercent = 0.15f;

    public bool IsActive => _isActive;
    public string ConnectedEditionName { get; private set; } = "";
    public string? LastError { get; private set; }

    public VoicemeeterSdkBridge()
    {
        _pinnedCallback = OnAudioCallback;
    }

    public static string? FindInstalledDllPath()
    {
        try
        {
            string? dir = ReadVoicemeeterInstallDir(RegistryView.Registry64, UninstallSubKey64)
                          ?? ReadVoicemeeterInstallDir(RegistryView.Registry64, UninstallSubKey32)
                          ?? ReadVoicemeeterInstallDir(RegistryView.Registry32, UninstallSubKey32);

            if (!string.IsNullOrWhiteSpace(dir))
            {
                string dllName = Environment.Is64BitProcess ? "VoicemeeterRemote64.dll" : "VoicemeeterRemote.dll";
                string candidate = Path.Combine(dir, dllName);
                if (File.Exists(candidate))
                    return candidate;
            }

            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrWhiteSpace(pf86))
            {
                string fallback86 = Path.Combine(pf86, "VB", "Voicemeeter", "VoicemeeterRemote64.dll");
                if (File.Exists(fallback86))
                    return fallback86;
            }

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrWhiteSpace(pf))
            {
                string fallback64 = Path.Combine(pf, "VB", "Voicemeeter", "VoicemeeterRemote64.dll");
                if (File.Exists(fallback64))
                    return fallback64;
            }
        }
        catch { }

        return null;
    }

    public static bool IsVoicemeeterInstalled() => !string.IsNullOrEmpty(FindInstalledDllPath());

    private static string? ReadVoicemeeterInstallDir(RegistryView view, string subKeyPath)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var subKey = baseKey.OpenSubKey(subKeyPath);
            if (subKey?.GetValue("UninstallString") is not string raw || string.IsNullOrWhiteSpace(raw))
                return null;

            string trimmed = raw.Trim();
            if (trimmed.StartsWith('"'))
            {
                int endQuote = trimmed.IndexOf('"', 1);
                if (endQuote > 1)
                    trimmed = trimmed[1..endQuote];
            }
            else
            {
                int exeIdx = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exeIdx > 0)
                    trimmed = trimmed[..(exeIdx + 4)];
            }

            return Path.GetDirectoryName(trimmed);
        }
        catch
        {
            return null;
        }
    }

    private bool EnsureDllLoaded()
    {
        if (_dllHandle != IntPtr.Zero)
            return true;

        string? dllPath = FindInstalledDllPath();
        if (string.IsNullOrEmpty(dllPath) || !NativeLibrary.TryLoad(dllPath, out _dllHandle))
            return false;

        try
        {
            _login = GetProc<FnLogin>("VBVMR_Login");
            _logout = GetProc<FnLogout>("VBVMR_Logout");
            _runVm = GetProc<FnRunVoicemeeter>("VBVMR_RunVoicemeeter");
            _getVmType = GetProc<FnGetVoicemeeterType>("VBVMR_GetVoicemeeterType");
            _isDirty = GetProc<FnIsParametersDirty>("VBVMR_IsParametersDirty");
            _getParamFloat = GetProc<FnGetParameterFloat>("VBVMR_GetParameterFloat");
            _setParamFloat = GetProc<FnSetParameterFloat>("VBVMR_SetParameterFloat");
            _cbRegister = GetProc<FnAudioCallbackRegister>("VBVMR_AudioCallbackRegister");
            _cbStart = GetProc<FnAudioCallbackStart>("VBVMR_AudioCallbackStart");
            _cbStop = GetProc<FnAudioCallbackStop>("VBVMR_AudioCallbackStop");
            _cbUnregister = GetProc<FnAudioCallbackUnregister>("VBVMR_AudioCallbackUnregister");

            return _login != null && _logout != null && _cbRegister != null &&
                   _cbStart != null && _cbStop != null && _cbUnregister != null;
        }
        catch
        {
            return false;
        }
    }

    private T? GetProc<T>(string name) where T : Delegate
    {
        if (_dllHandle != IntPtr.Zero && NativeLibrary.TryGetExport(_dllHandle, name, out IntPtr addr) && addr != IntPtr.Zero)
            return Marshal.GetDelegateForFunctionPointer<T>(addr);
        return null;
    }

    public bool Start(VoiceIsolationProcessor processor, int stripNumber, Action<ReadOnlySpan<float>>? monitorSink48k)
    {
        Stop();

        _processor = processor;
        _monitorSink48k = monitorSink48k;
        _stripNumber = Math.Clamp(stripNumber, 1, 5);
        LastError = null;
        ConnectedEditionName = "";

        if (!EnsureDllLoaded() || _login == null || _cbRegister == null || _cbStart == null)
        {
            LastError = Loc.Get("vm_err_not_installed");
            return false;
        }

        int loginRep = _login();
        if (loginRep < 0)
        {
            LastError = Loc.Get("vm_err_login");
            return false;
        }
        _loggedIn = true;

        // If loginRep == 1, Voicemeeter wasn't running yet -> optionally launch it and wait briefly
        if (loginRep == 1)
        {
            try { _runVm?.Invoke(1); } catch { }
            Thread.Sleep(600);
        }

        try { _isDirty?.Invoke(); } catch { }

        int vmType = 1;
        if (_getVmType != null && _getVmType(out int detectedType) == 0 && detectedType >= 1)
            vmType = detectedType;

        int maxHardwareStrips = vmType switch
        {
            3 => 5, // Voicemeeter Potato
            2 => 3, // Voicemeeter Banana
            _ => 2  // Voicemeeter Standard
        };
        if (_stripNumber > maxHardwareStrips)
            _stripNumber = 1;

        ConnectedEditionName = vmType switch
        {
            3 => "Voicemeeter Potato",
            2 => "Voicemeeter Banana",
            _ => "Voicemeeter"
        };

        byte[] clientName = new byte[64];
        byte[] nameBytes = Encoding.ASCII.GetBytes("SoloVoice AI");
        Array.Copy(nameBytes, clientName, Math.Min(nameBytes.Length, 63));

        int regRep = _cbRegister(VBVMR_AUDIOCALLBACK_IN, _pinnedCallback, IntPtr.Zero, clientName);
        if (regRep != 0)
        {
            string busyBy = Encoding.ASCII.GetString(clientName).TrimEnd('\0');
            LastError = regRep == 1
                ? Loc.Fmt("vm_err_busy", string.IsNullOrWhiteSpace(busyBy) ? "Other App" : busyBy)
                : Loc.Get("vm_err_login");
            Stop();
            return false;
        }
        _callbackRegistered = true;

        // Automatically activate Voicemeeter's Pre-Fader Input Insert on the chosen microphone strip
        EnableStripPatchInsert((_stripNumber - 1) * 2);

        int startRep = _cbStart();
        if (startRep < 0)
        {
            LastError = Loc.Get("vm_err_login");
            Stop();
            return false;
        }

        _isActive = true;
        return true;
    }

    private void EnableStripPatchInsert(int chLeft)
    {
        try
        {
            if (_setParamFloat == null) return;
            _prevInsertLeft = 0f;
            _prevInsertRight = 0f;
            if (_getParamFloat != null)
            {
                _getParamFloat($"Patch.insert[{chLeft}]", out _prevInsertLeft);
                _getParamFloat($"Patch.insert[{chLeft + 1}]", out _prevInsertRight);
            }
            _setParamFloat($"Patch.insert[{chLeft}]", 1.0f);
            _setParamFloat($"Patch.insert[{chLeft + 1}]", 1.0f);
            _enabledInsertChLeft = chLeft;
        }
        catch { }
    }

    private void RestoreStripPatchInsert()
    {
        if (_enabledInsertChLeft < 0) return;
        try
        {
            if (_setParamFloat != null)
            {
                _setParamFloat($"Patch.insert[{_enabledInsertChLeft}]", _prevInsertLeft);
                _setParamFloat($"Patch.insert[{_enabledInsertChLeft + 1}]", _prevInsertRight);
            }
        }
        catch { }
        _enabledInsertChLeft = -1;
    }

    public void Stop()
    {
        _isActive = false;

        if (_callbackRegistered)
        {
            try { _cbStop?.Invoke(); } catch { }
            RestoreStripPatchInsert();
            try { _cbUnregister?.Invoke(); } catch { }
            _callbackRegistered = false;
        }

        if (_loggedIn)
        {
            try { _logout?.Invoke(); } catch { }
            _loggedIn = false;
        }
    }

    private int OnAudioCallback(IntPtr lpUser, int nCommand, IntPtr lpData, int nnn)
    {
        switch (nCommand)
        {
            case VBVMR_CBCOMMAND_STARTING:
            case VBVMR_CBCOMMAND_ENDING:
                return 0;

            case VBVMR_CBCOMMAND_CHANGE:
                // Voicemeeter engine restarted or changed device -> seamlessly re-start audio callback stream
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    Thread.Sleep(60);
                    if (_isActive && _callbackRegistered)
                    {
                        try { _cbStart?.Invoke(); } catch { }
                    }
                });
                return 0;

            case VBVMR_CBCOMMAND_BUFFER_IN:
                if (lpData != IntPtr.Zero)
                    ProcessInputInsertBuffer((byte*)lpData);
                return 0;

            default:
                return 0;
        }
    }

    private void ProcessInputInsertBuffer(byte* basePtr)
    {
        // VBVMR_T_AUDIOBUFFER exact Win64/Win32 layout:
        // 4 x 32-bit C long (16 bytes), followed by float* r[128] and float* w[128]
        int sr = *(int*)(basePtr + 0);
        int nbs = *(int*)(basePtr + 4);
        int nbi = *(int*)(basePtr + 8);
        int nbo = *(int*)(basePtr + 12);

        if (nbs <= 0 || nbs > _monoIn.Length || sr <= 0)
            return;

        int ptrSize = sizeof(IntPtr);
        float** readPtrs = (float**)(basePtr + 16);
        float** writePtrs = (float**)(basePtr + 16 + 128 * ptrSize);

        int chLeft = (_stripNumber - 1) * 2;
        int chRight = chLeft + 1;
        int totalCh = Math.Min(nbi, nbo);
        long byteCount = (long)nbs * sizeof(float);

        // 1. Pass through all unselected Voicemeeter insert channels untouched
        for (int ch = 0; ch < totalCh; ch++)
        {
            if (ch == chLeft || ch == chRight)
                continue;

            float* src = readPtrs[ch];
            float* dst = writePtrs[ch];
            if (src != null && dst != null && src != dst)
                Buffer.MemoryCopy(src, dst, byteCount, byteCount);
        }

        var proc = _processor;
        if (proc == null || chLeft >= totalCh)
            return;

        float* inL = readPtrs[chLeft];
        float* inR = chRight < totalCh ? readPtrs[chRight] : inL;
        float* outL = writePtrs[chLeft];
        float* outR = chRight < totalCh ? writePtrs[chRight] : null;

        if (inL == null || outL == null)
            return;

        // 2. Mix selected strip L/R to mono (gracefully handling single-channel XLR interfaces)
        if (inR != null && inR != inL)
        {
            for (int i = 0; i < nbs; i++)
            {
                float l = inL[i];
                float r = inR[i];
                _monoIn[i] = MathF.Abs(l) > MathF.Abs(r) * 8f ? l : (l + r) * 0.5f;
            }
        }
        else
        {
            for (int i = 0; i < nbs; i++)
                _monoIn[i] = inL[i];
        }

        // 3. Run SoloVoice AI neural voice isolation (direct 48 kHz fast path or resampled fallback)
        long t0 = Stopwatch.GetTimestamp();
        float estLatencyMs = 16.0f + (nbs * 1000f / sr);

        if (sr == AudioEngine.TargetSampleRate)
        {
            proc.Process(_monoIn.AsSpan(0, nbs), _monoOut.AsSpan(0, nbs), _measuredCpuPercent, estLatencyMs);
            _monitorSink48k?.Invoke(_monoOut.AsSpan(0, nbs));
        }
        else
        {
            int frames48 = Math.Clamp((int)Math.Round(nbs * (48000.0 / sr)), 1, _buf48In.Length);
            ResampleLinear(_monoIn.AsSpan(0, nbs), _buf48In.AsSpan(0, frames48));
            proc.Process(_buf48In.AsSpan(0, frames48), _buf48Out.AsSpan(0, frames48), _measuredCpuPercent, estLatencyMs);
            _monitorSink48k?.Invoke(_buf48Out.AsSpan(0, frames48));
            ResampleLinear(_buf48Out.AsSpan(0, frames48), _monoOut.AsSpan(0, nbs));
        }

        long t1 = Stopwatch.GetTimestamp();
        _dspTicksAccum += (t1 - t0);
        long wallElapsed = t1 - _windowStartStamp;
        if (wallElapsed >= Stopwatch.Frequency / 2)
        {
            float rawCpu = (float)((double)_dspTicksAccum / (wallElapsed * _cpuCores) * 100.0);
            _measuredCpuPercent = Math.Clamp(rawCpu, 0.05f, 99f);
            _dspTicksAccum = 0;
            _windowStartStamp = t1;
        }

        // 4. Write clean voice back to Voicemeeter strip Left & Right insert buffers
        for (int i = 0; i < nbs; i++)
        {
            float s = _monoOut[i];
            outL[i] = s;
            if (outR != null) outR[i] = s;
        }
    }

    private static void ResampleLinear(ReadOnlySpan<float> src, Span<float> dst)
    {
        int sLen = src.Length;
        int dLen = dst.Length;
        if (sLen <= 1 || dLen <= 1)
        {
            if (sLen > 0 && dLen > 0) dst.Fill(src[0]);
            return;
        }

        double step = (double)(sLen - 1) / (dLen - 1);
        for (int i = 0; i < dLen; i++)
        {
            double pos = i * step;
            int idx = (int)pos;
            float frac = (float)(pos - idx);
            float a = src[idx];
            float b = idx + 1 < sLen ? src[idx + 1] : a;
            dst[i] = a + (b - a) * frac;
        }
    }

    public void Dispose()
    {
        Stop();
        if (_dllHandle != IntPtr.Zero)
        {
            try { NativeLibrary.Free(_dllHandle); } catch { }
            _dllHandle = IntPtr.Zero;
        }
    }
}
