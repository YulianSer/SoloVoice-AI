using System.Diagnostics;
using System.Runtime.InteropServices;
using SoloVoice.Dsp;

namespace SoloVoice.Audio;

/// <summary>
/// Manages low-latency WASAPI Shared Mode Capture -> VoiceIsolationProcessor -> Virtual Cable Render + Headphone Monitor + A/B Clip Playback.
/// </summary>
public sealed class AudioEngine : IDisposable
{
    public const int TargetSampleRate = 48000;

    private readonly VoiceIsolationProcessor _processor = new();
    private readonly VoicemeeterSdkBridge _vmBridge = new();
    private Thread? _workerThread;
    private volatile bool _running;

    private string? _inputDeviceId;
    private string? _outputCableDeviceId;
    private string? _monitorDeviceId;
    private volatile bool _monitorEnabled;
    private volatile bool _isCableEndpointConnected;
    private long _lastCapturePacketTick;

    // Lock-free 48kHz ring buffer for headphone sidetone when Voicemeeter SDK mode is active
    private readonly float[] _vmMonRing = new float[16384];
    private volatile int _vmMonWrite;
    private volatile int _vmMonRead;

    // One-shot A/B buffer playback over headphones
    private volatile float[]? _clipSamples;
    private volatile int _clipReadPos;

    public VoiceIsolationProcessor Processor => _processor;
    public VoicemeeterSdkBridge VoicemeeterBridge => _vmBridge;
    public bool IsVoicemeeterModeActive => _vmBridge.IsActive;
    public bool IsRunning => _running || _vmBridge.IsActive;
    public string? CurrentInputDeviceId => _inputDeviceId;
    public string? CurrentOutputCableDeviceId => _outputCableDeviceId;
    public bool IsCableEndpointConnected => _isCableEndpointConnected;
    public void UpdateMonitorDevice(string? monitorHeadphonesId) => _monitorDeviceId = monitorHeadphonesId;

    public bool MonitorEnabled
    {
        get => _monitorEnabled;
        set => _monitorEnabled = value;
    }

    public string? ActiveError { get; private set; }

    public bool IsStreamHealthyAndDelivering(bool requireVirtualCableOutput)
    {
        if (_vmBridge.IsActive)
            return true;

        if (!_running || !string.IsNullOrEmpty(ActiveError))
            return false;

        if (requireVirtualCableOutput && !_isCableEndpointConnected)
            return false;

        long lastTick = Volatile.Read(ref _lastCapturePacketTick);
        if (lastTick > 0 && Environment.TickCount64 - lastTick > 8000)
            return false;

        return true;
    }

    public bool StartVoicemeeterSdk(int stripNumber, string? monitorHeadphonesId)
    {
        Stop();

        _monitorDeviceId = monitorHeadphonesId;
        _vmMonWrite = 0;
        _vmMonRead = 0;
        ActiveError = null;

        bool ok = _vmBridge.Start(_processor, stripNumber, PushVoicemeeterMonitorSamples);
        if (!ok)
        {
            ActiveError = _vmBridge.LastError;
            return false;
        }

        _running = true;
        _workerThread = new Thread(VoicemeeterMonitorLoop)
        {
            Name = "SoloVoice-VM-HeadphoneMonitor",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal
        };
        _workerThread.SetApartmentState(ApartmentState.MTA);
        _workerThread.Start();
        return true;
    }

    private void PushVoicemeeterMonitorSamples(ReadOnlySpan<float> samples48k)
    {
        if (!_monitorEnabled || _clipSamples != null)
            return;

        int mask = _vmMonRing.Length - 1;
        int w = _vmMonWrite;
        for (int i = 0; i < samples48k.Length; i++)
        {
            _vmMonRing[w & mask] = samples48k[i];
            w++;
        }
        _vmMonWrite = w;
    }

    private void VoicemeeterMonitorLoop()
    {
        WasapiRenderEndpoint? monitorEndpoint = null;
        bool monitorEndpointActive = false;
        float[] frameBuf = new float[512];
        int mask = _vmMonRing.Length - 1;

        try
        {
            while (_running)
            {
                bool needMonitor = _monitorEnabled || _clipSamples != null;
                if (!needMonitor)
                {
                    if (monitorEndpointActive)
                    {
                        monitorEndpoint?.Dispose();
                        monitorEndpoint = null;
                        monitorEndpointActive = false;
                    }
                    _vmMonRead = _vmMonWrite;
                    Thread.Sleep(25);
                    continue;
                }

                if (!monitorEndpointActive && !string.IsNullOrWhiteSpace(_monitorDeviceId))
                {
                    monitorEndpoint = WasapiRenderEndpoint.Open(_monitorDeviceId);
                    monitorEndpointActive = true;
                }

                var activeClip = _clipSamples;
                if (activeClip != null)
                {
                    int pos = _clipReadPos;
                    int remain = activeClip.Length - pos;
                    if (remain <= 0)
                    {
                        _clipSamples = null;
                    }
                    else
                    {
                        int copy = Math.Min(480, remain);
                        Array.Copy(activeClip, pos, frameBuf, 0, copy);
                        _clipReadPos = pos + copy;
                        if (_clipReadPos >= activeClip.Length)
                            _clipSamples = null;
                        monitorEndpoint?.WriteMonoSamples(frameBuf.AsSpan(0, copy));
                    }
                    Thread.Sleep(9);
                }
                else if (_monitorEnabled)
                {
                    int avail = _vmMonWrite - _vmMonRead;
                    if (avail > _vmMonRing.Length / 2)
                    {
                        _vmMonRead = _vmMonWrite - 480;
                        avail = 480;
                    }
                    if (avail >= 240)
                    {
                        int count = Math.Min(avail, frameBuf.Length);
                        int r = _vmMonRead;
                        for (int i = 0; i < count; i++)
                            frameBuf[i] = _vmMonRing[(r + i) & mask];
                        _vmMonRead = r + count;
                        monitorEndpoint?.WriteMonoSamples(frameBuf.AsSpan(0, count));
                    }
                    Thread.Sleep(5);
                }
            }
        }
        finally
        {
            monitorEndpoint?.Dispose();
        }
    }

    public void Start(string? inputDeviceId, string? outputCableDeviceId, string? monitorHeadphonesId)
    {
        Stop();

        _inputDeviceId = inputDeviceId;
        _outputCableDeviceId = outputCableDeviceId;
        _monitorDeviceId = monitorHeadphonesId;
        ActiveError = null;

        if (string.IsNullOrWhiteSpace(_inputDeviceId))
        {
            ActiveError = SoloVoice.Services.Loc.Get("err_no_mic");
            return;
        }

        _running = true;
        _workerThread = new Thread(AudioLoop)
        {
            Name = "SoloVoice-WASAPI-Realtime",
            IsBackground = true,
            Priority = ThreadPriority.Highest
        };
        _workerThread.SetApartmentState(ApartmentState.MTA);
        _workerThread.Start();
    }

    public void Stop()
    {
        _running = false;
        _vmBridge.Stop();
        if (_workerThread is { IsAlive: true })
        {
            _workerThread.Join(800);
        }
        _workerThread = null;
    }

    public void PlayClipToMonitor(float[]? samples)
    {
        if (samples == null || samples.Length == 0) return;
        _clipReadPos = 0;
        _clipSamples = samples;
    }

    public void StopClipPlayback()
    {
        _clipSamples = null;
        _clipReadPos = 0;
    }

    public bool IsPlayingClip => _clipSamples != null;

    private sealed class WasapiRenderEndpoint : IDisposable
    {
        public IMMDevice? Device;
        public IAudioClient? Client;
        public IAudioRenderClient? Render;
        public int Channels;
        public uint BufferFrames;

        public static WasapiRenderEndpoint? Open(string? deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return null;

            IMMDevice? dev = AudioDeviceManager.GetNativeDeviceById(deviceId);
            if (dev == null) return null;

            Guid iidClient = WasapiGuids.IID_IAudioClient;
            if (dev.Activate(ref iidClient, NativeMethods.CLSCTX_ALL, IntPtr.Zero, out object clientObj) != 0 ||
                clientObj is not IAudioClient client)
            {
                Marshal.ReleaseComObject(dev);
                return null;
            }

            uint flags = NativeMethods.AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | NativeMethods.AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
            long bufferDurationHns = 30_0000; // 30 ms safety buffer for render endpoint (prevents underruns, actual fill kept low!)

            int channels = 2;
            if (!InitializeFloat48k(client, 2, flags, bufferDurationHns))
            {
                channels = 1;
                if (!InitializeFloat48k(client, 1, flags, bufferDurationHns))
                {
                    Marshal.ReleaseComObject(client);
                    Marshal.ReleaseComObject(dev);
                    return null;
                }
            }

            client.GetBufferSize(out uint bufFrames);
            Guid iidRender = WasapiGuids.IID_IAudioRenderClient;
            if (client.GetService(ref iidRender, out object renderObj) != 0 || renderObj is not IAudioRenderClient render)
            {
                Marshal.ReleaseComObject(client);
                Marshal.ReleaseComObject(dev);
                return null;
            }

            client.Start();
            return new WasapiRenderEndpoint
            {
                Device = dev,
                Client = client,
                Render = render,
                Channels = channels,
                BufferFrames = bufFrames
            };
        }

        public unsafe bool WriteMonoSamples(ReadOnlySpan<float> mono)
        {
            if (Client == null || Render == null)
                return false;
            if (mono.IsEmpty)
                return true;

            int hrPad = Client.GetCurrentPadding(out uint padding);
            if (hrPad != 0)
                return hrPad >= 0;

            // Prevent latency buildup if output clock runs slightly slower than input clock (~24ms cap)
            int availableSpace = (int)BufferFrames - (int)padding;
            int maxAllowedPadding = TargetSampleRate * 28 / 1000; // 28 ms
            if ((int)padding > maxAllowedPadding)
                return true;

            int toWrite = Math.Min(mono.Length, availableSpace);
            if (toWrite <= 0)
                return true;

            int hrBuf = Render.GetBuffer((uint)toWrite, out IntPtr ptr);
            if (hrBuf != 0 || ptr == IntPtr.Zero)
                return hrBuf >= 0;

            float* dst = (float*)ptr;
            if (Channels == 1)
            {
                for (int i = 0; i < toWrite; i++)
                    dst[i] = mono[i];
            }
            else
            {
                for (int i = 0; i < toWrite; i++)
                {
                    float s = mono[i];
                    dst[i * 2] = s;
                    dst[i * 2 + 1] = s;
                }
            }

            int hrRel = Render.ReleaseBuffer((uint)toWrite, 0);
            return hrRel >= 0;
        }

        public void Dispose()
        {
            try { Client?.Stop(); } catch { }
            if (Render != null) Marshal.ReleaseComObject(Render);
            if (Client != null) Marshal.ReleaseComObject(Client);
            if (Device != null) Marshal.ReleaseComObject(Device);
        }
    }

    private static bool InitializeFloat48k(IAudioClient client, int channels, uint flags, long durationHns)
    {
        WaveFormatEx fmt = WaveFormatEx.CreateIeeeFloat(TargetSampleRate, channels);
        IntPtr fmtPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveFormatEx>());
        try
        {
            Marshal.StructureToPtr(fmt, fmtPtr, false);
            int hr = client.Initialize(AudioClientShareMode.Shared, flags, durationHns, 0, fmtPtr, IntPtr.Zero);
            return hr == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(fmtPtr);
        }
    }

    private unsafe void AudioLoop()
    {
        IMMDevice? capDevice = null;
        IAudioClient? capClient = null;
        IAudioCaptureClient? capService = null;
        EventWaitHandle? captureEvent = null;
        WasapiRenderEndpoint? cableEndpoint = null;
        WasapiRenderEndpoint? monitorEndpoint = null;
        bool monitorEndpointActive = false;

        try
        {
            capDevice = AudioDeviceManager.GetNativeDeviceById(_inputDeviceId!);
            if (capDevice == null)
            {
                ActiveError = SoloVoice.Services.Loc.Get("err_open_mic");
                _running = false;
                return;
            }

            Guid iidClient = WasapiGuids.IID_IAudioClient;
            if (capDevice.Activate(ref iidClient, NativeMethods.CLSCTX_ALL, IntPtr.Zero, out object clientObj) != 0 ||
                clientObj is not IAudioClient cClient)
            {
                ActiveError = "Не удалось активировать аудиоклиент микрофона.";
                _running = false;
                return;
            }
            capClient = cClient;

            captureEvent = new EventWaitHandle(false, EventResetMode.AutoReset);
            uint capFlags = NativeMethods.AUDCLNT_STREAMFLAGS_EVENTCALLBACK
                            | NativeMethods.AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM
                            | NativeMethods.AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;

            long capBufferHns = 20_0000; // 20 ms low-latency shared capture buffer
            int capChannels = 1;
            if (!InitializeFloat48k(capClient, 1, capFlags, capBufferHns))
            {
                capChannels = 2;
                if (!InitializeFloat48k(capClient, 2, capFlags, capBufferHns))
                {
                    // Fallback without event callback (5ms timer polling) if driver doesn't support EVENTCALLBACK + AUTOCONVERTPCM together
                    capFlags = NativeMethods.AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | NativeMethods.AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
                    captureEvent.Dispose();
                    captureEvent = null;

                    capChannels = 1;
                    if (!InitializeFloat48k(capClient, 1, capFlags, capBufferHns))
                    {
                        capChannels = 2;
                        if (!InitializeFloat48k(capClient, 2, capFlags, capBufferHns))
                        {
                            ActiveError = "Драйвер микрофона не поддержал стандартный режим захвата WASAPI.";
                            _running = false;
                            return;
                        }
                    }
                }
            }

            if (captureEvent != null)
            {
                capClient.SetEventHandle(captureEvent.SafeWaitHandle.DangerousGetHandle());
            }

            Guid iidCap = WasapiGuids.IID_IAudioCaptureClient;
            if (capClient.GetService(ref iidCap, out object capObj) != 0 || capObj is not IAudioCaptureClient cService)
            {
                ActiveError = "Не удалось запустить поток чтения с микрофона.";
                _running = false;
                return;
            }
            capService = cService;

            // Open Virtual Cable output if configured
            if (!string.IsNullOrWhiteSpace(_outputCableDeviceId))
            {
                cableEndpoint = WasapiRenderEndpoint.Open(_outputCableDeviceId);
            }
            _isCableEndpointConnected = cableEndpoint != null;
            Volatile.Write(ref _lastCapturePacketTick, Environment.TickCount64);
            long lastCableRetryTick = Environment.TickCount64;

            capClient.Start();

            float[] monoIn = new float[4096];
            float[] monoOut = new float[4096];
            float[] clipMix = new float[4096];

            int cpuCores = Math.Max(1, Environment.ProcessorCount);
            long windowStartStamp = Stopwatch.GetTimestamp();
            long dspTicksAccum = 0;
            float measuredCpuPercent = 0.15f;
            const float estimatedLatencyMs = 21.3f; // ~5.3ms WASAPI period + 16ms lookahead

            while (_running)
            {
                if (captureEvent != null)
                    captureEvent.WaitOne(12);
                else
                    Thread.Sleep(4);

                // Lazily open/close headphone monitor endpoint only when Monitor or A/B Clip Playback is active!
                bool needMonitor = _monitorEnabled || _clipSamples != null;
                if (needMonitor && !monitorEndpointActive && !string.IsNullOrWhiteSpace(_monitorDeviceId))
                {
                    if (_monitorDeviceId != _outputCableDeviceId)
                        monitorEndpoint = WasapiRenderEndpoint.Open(_monitorDeviceId);
                    monitorEndpointActive = true;
                }
                else if (!needMonitor && monitorEndpointActive)
                {
                    monitorEndpoint?.Dispose();
                    monitorEndpoint = null;
                    monitorEndpointActive = false;
                }

                // Auto-retry opening virtual cable render endpoint if it wasn't ready at startup
                if (cableEndpoint == null && !string.IsNullOrWhiteSpace(_outputCableDeviceId))
                {
                    long nowTick = Environment.TickCount64;
                    if (nowTick - lastCableRetryTick >= 1500)
                    {
                        lastCableRetryTick = nowTick;
                        cableEndpoint = WasapiRenderEndpoint.Open(_outputCableDeviceId);
                        _isCableEndpointConnected = cableEndpoint != null;
                    }
                }

                int hrPacket;
                while ((hrPacket = capService.GetNextPacketSize(out uint packetFrames)) == 0 && packetFrames > 0)
                {
                    Volatile.Write(ref _lastCapturePacketTick, Environment.TickCount64);

                    if (capService.GetBuffer(out IntPtr dataPtr, out uint framesRead, out uint bufferFlags, out _, out _) != 0)
                        break;

                    int frames = (int)Math.Min(framesRead, (uint)monoIn.Length);
                    bool silent = (bufferFlags & NativeMethods.AUDCLNT_BUFFERFLAGS_SILENT) != 0 || dataPtr == IntPtr.Zero;

                    if (silent)
                    {
                        Array.Clear(monoIn, 0, frames);
                    }
                    else
                    {
                        float* src = (float*)dataPtr;
                        if (capChannels == 1)
                        {
                            for (int i = 0; i < frames; i++)
                                monoIn[i] = src[i];
                        }
                        else
                        {
                            for (int i = 0; i < frames; i++)
                            {
                                float l = src[i * 2];
                                float r = src[i * 2 + 1];
                                // Handle single-channel XLR interfaces (e.g. Left-only) gracefully without -6dB loss
                                monoIn[i] = MathF.Abs(l) > MathF.Abs(r) * 8f ? l : (l + r) * 0.5f;
                            }
                        }
                    }

                    capService.ReleaseBuffer(framesRead);

                    long t0 = Stopwatch.GetTimestamp();
                    _processor.Process(monoIn.AsSpan(0, frames), monoOut.AsSpan(0, frames), measuredCpuPercent, estimatedLatencyMs);
                    long t1 = Stopwatch.GetTimestamp();
                    dspTicksAccum += (t1 - t0);

                    long wallElapsed = t1 - windowStartStamp;
                    if (wallElapsed >= Stopwatch.Frequency / 2) // update CPU reading every 500 ms
                    {
                        float rawCpu = (float)((double)dspTicksAccum / (wallElapsed * cpuCores) * 100.0);
                        measuredCpuPercent = Math.Clamp(rawCpu, 0.05f, 99f);
                        dspTicksAccum = 0;
                        windowStartStamp = t1;
                    }

                    // Send isolated microphone audio to Virtual Cable (for Discord & Games) with auto-reopen on endpoint reset
                    if (cableEndpoint != null && !cableEndpoint.WriteMonoSamples(monoOut.AsSpan(0, frames)))
                    {
                        cableEndpoint.Dispose();
                        cableEndpoint = !string.IsNullOrWhiteSpace(_outputCableDeviceId)
                            ? WasapiRenderEndpoint.Open(_outputCableDeviceId)
                            : null;
                        _isCableEndpointConnected = cableEndpoint != null;
                    }

                    // Handle Headphone Monitoring or A/B Test Playback
                    var activeClip = _clipSamples;
                    if (activeClip != null)
                    {
                        int pos = _clipReadPos;
                        int remain = activeClip.Length - pos;
                        if (remain <= 0)
                        {
                            _clipSamples = null;
                        }
                        else
                        {
                            int copy = Math.Min(frames, remain);
                            Array.Copy(activeClip, pos, clipMix, 0, copy);
                            if (copy < frames)
                                Array.Clear(clipMix, copy, frames - copy);
                            _clipReadPos = pos + copy;
                            if (_clipReadPos >= activeClip.Length)
                                _clipSamples = null;

                            if (monitorEndpoint != null)
                            {
                                if (!monitorEndpoint.WriteMonoSamples(clipMix.AsSpan(0, frames)))
                                {
                                    monitorEndpoint.Dispose();
                                    monitorEndpoint = null;
                                    monitorEndpointActive = false;
                                }
                            }
                            else if (_monitorDeviceId == _outputCableDeviceId)
                            {
                                cableEndpoint?.WriteMonoSamples(clipMix.AsSpan(0, frames));
                            }
                        }
                    }
                    else if (_monitorEnabled)
                    {
                        if (monitorEndpoint != null && !monitorEndpoint.WriteMonoSamples(monoOut.AsSpan(0, frames)))
                        {
                            monitorEndpoint.Dispose();
                            monitorEndpoint = null;
                            monitorEndpointActive = false;
                        }
                    }
                }

                if (hrPacket < 0)
                {
                    ActiveError = SoloVoice.Services.Loc.Get("err_open_mic");
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            ActiveError = $"Ошибка аудиопотока: {ex.Message}";
        }
        finally
        {
            try { capClient?.Stop(); } catch { }
            cableEndpoint?.Dispose();
            monitorEndpoint?.Dispose();
            captureEvent?.Dispose();
            if (capService != null) Marshal.ReleaseComObject(capService);
            if (capClient != null) Marshal.ReleaseComObject(capClient);
            if (capDevice != null) Marshal.ReleaseComObject(capDevice);
            _isCableEndpointConnected = false;
            _running = false;
        }
    }

    public void Dispose()
    {
        Stop();
        _vmBridge.Dispose();
        _processor.Dispose();
    }
}
