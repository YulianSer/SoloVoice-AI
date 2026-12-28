using System.Reflection;
using System.Runtime.InteropServices;

namespace SoloVoice.Audio;

internal enum PaStreamDirection : int
{
    Playback = 1,
    Record = 2
}

internal enum PaSampleFormat : int
{
    U8 = 0,
    S16LE = 3,
    Float32LE = 5
}

[StructLayout(LayoutKind.Sequential)]
internal struct PaSampleSpec
{
    public PaSampleFormat format;
    public uint rate;
    public byte channels;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PaBufferAttr
{
    public uint maxlength;
    public uint tlength;
    public uint prebuf;
    public uint minreq;
    public uint fragsize;
}

/// <summary>
/// Direct P/Invoke bindings to Linux's standard libpulse-simple / libpulse (works seamlessly on both
/// modern PipeWire via pipewire-pulse and classic PulseAudio across Ubuntu, Debian, Fedora, Arch, openSUSE).
/// </summary>
internal static class PulseAudioSimpleInterop
{
    private const string LibPulseSimple = "libpulse-simple.so.0";
    private const string LibPulse = "libpulse.so.0";

    private static int _resolverRegistered;
    private static int _availabilityChecked;
    private static bool _isAvailable;

    public static void EnsureResolverRegistered()
    {
        if (Interlocked.Exchange(ref _resolverRegistered, 1) != 0)
            return;

        NativeLibrary.SetDllImportResolver(typeof(PulseAudioSimpleInterop).Assembly, ResolveNativeLibrary);
    }

    private static IntPtr ResolveNativeLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName == LibPulseSimple)
        {
            string[] candidates =
            [
                "libpulse-simple.so.0",
                "libpulse-simple.so",
                "/usr/lib/x86_64-linux-gnu/libpulse-simple.so.0",
                "/usr/lib64/libpulse-simple.so.0",
                "/usr/lib/libpulse-simple.so.0"
            ];
            foreach (string c in candidates)
            {
                if (NativeLibrary.TryLoad(c, out IntPtr handle))
                    return handle;
            }
        }
        else if (libraryName == LibPulse)
        {
            string[] candidates =
            [
                "libpulse.so.0",
                "libpulse.so",
                "/usr/lib/x86_64-linux-gnu/libpulse.so.0",
                "/usr/lib64/libpulse.so.0",
                "/usr/lib/libpulse.so.0"
            ];
            foreach (string c in candidates)
            {
                if (NativeLibrary.TryLoad(c, out IntPtr handle))
                    return handle;
            }
        }
        else if (libraryName == "rnnoise")
        {
            string localSo = Path.Combine(AppContext.BaseDirectory, "librnnoise.so");
            if (File.Exists(localSo) && NativeLibrary.TryLoad(localSo, out IntPtr localHandle))
                return localHandle;

            string[] sysCandidates =
            [
                "librnnoise.so.0",
                "librnnoise.so",
                "/usr/lib/x86_64-linux-gnu/librnnoise.so.0",
                "/usr/lib64/librnnoise.so.0",
                "/usr/lib/librnnoise.so.0"
            ];
            foreach (string c in sysCandidates)
            {
                if (NativeLibrary.TryLoad(c, out IntPtr h))
                    return h;
            }
        }

        return IntPtr.Zero;
    }

    public static bool IsPulseSimpleLibraryLoaded()
    {
        EnsureResolverRegistered();
        if (_availabilityChecked != 0)
            return _isAvailable;

        try
        {
            IntPtr h = ResolveNativeLibrary(LibPulseSimple, typeof(PulseAudioSimpleInterop).Assembly, null);
            _isAvailable = h != IntPtr.Zero;
        }
        catch
        {
            _isAvailable = false;
        }

        Volatile.Write(ref _availabilityChecked, 1);
        return _isAvailable;
    }

    public static void ResetAvailabilityCache() => Volatile.Write(ref _availabilityChecked, 0);

    [DllImport(LibPulseSimple, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr pa_simple_new(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? server,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
        PaStreamDirection dir,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? dev,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string streamName,
        ref PaSampleSpec ss,
        IntPtr map,
        ref PaBufferAttr attr,
        out int error);

    [DllImport(LibPulseSimple, CallingConvention = CallingConvention.Cdecl)]
    public static extern void pa_simple_free(IntPtr s);

    [DllImport(LibPulseSimple, CallingConvention = CallingConvention.Cdecl)]
    public static extern unsafe int pa_simple_read(IntPtr s, void* data, nuint bytes, out int error);

    [DllImport(LibPulseSimple, CallingConvention = CallingConvention.Cdecl)]
    public static extern unsafe int pa_simple_write(IntPtr s, void* data, nuint bytes, out int error);

    [DllImport(LibPulseSimple, CallingConvention = CallingConvention.Cdecl)]
    public static extern int pa_simple_flush(IntPtr s, out int error);

    [DllImport(LibPulse, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr pa_strerror(int error);

    public static string GetErrorString(int error)
    {
        try
        {
            IntPtr ptr = pa_strerror(error);
            if (ptr != IntPtr.Zero)
                return Marshal.PtrToStringUTF8(ptr) ?? $"PA error {error}";
        }
        catch { }
        return $"PA error {error}";
    }
}
