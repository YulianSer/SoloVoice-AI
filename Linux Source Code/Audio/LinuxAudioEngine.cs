using System.Diagnostics;
using SoloVoice.Dsp;
using SoloVoice.Services;

namespace SoloVoice.Audio;

/// <summary>
/// Real-time 48 kHz PipeWire / PulseAudio audio engine for Linux:
/// Physical Mic Capture + Physical Speaker `.monitor` Loopback (for AcousticEchoCanceller)
/// -> VoiceIsolationProcessor -> `solovoice_ai_sink` ("SoloVoice AI Microphone") + Headphone Monitor &amp; A/B Clip Playback.
/// </summary>
public sealed class AudioEngine : IDisposable
{
    public const int TargetSampleRate = 48000;
    private const int HopSamples = 256; // 5.33 ms hop matching VoiceIsolationProcessor

    private readonly VoiceIsolationProcessor _processor = new();
    private Thread? _workerThread;
    private Thread? _loopbackThread;
    private volatile bool _running;

    private string? _inputDeviceId;
    private string? _outputVirtualSinkId;
    private string? _monitorDeviceId;
    private volatile bool _monitorEnabled;
    private volatile bool _isVirtualMicConnected;
    private long _lastCapturePacketTick;

    // Lock-free 48 kHz ring buffer for `<default_sink>.monitor` speaker loopback AEC reference
    private const int LoopRingSize = 16384;
    private const int LoopRingMask = LoopRingSize - 1;
    private readonly float[] _loopRing = new float[LoopRingSize];
    private volatile int _loopWrite;
    private volatile int _loopRead;

    // One-shot 10-second A/B clip playback buffer
    private volatile float[]? _clipSamples;
    private volatile int _clipReadPos;

    public VoiceIsolationProcessor Processor => _processor;
    public bool IsRunning => _running;
    public string? CurrentInputDeviceId => _inputDeviceId;
    public string? CurrentOutputCableDeviceId => _outputVirtualSinkId;
    public bool IsCableEndpointConnected => _isVirtualMicConnected;
    public string? ActiveError { get; private set; }

    public bool MonitorEnabled
    {
        get => _monitorEnabled;
        set => _monitorEnabled = value;
    }

    public void UpdateMonitorDevice(string? monitorHeadphonesId) => _monitorDeviceId = monitorHeadphonesId;

    public bool IsStreamHealthyAndDelivering(bool requireVirtualMicOutput)
    {
        if (!_running || !string.IsNullOrEmpty(ActiveError))
            return false;

        if (requireVirtualMicOutput && !_isVirtualMicConnected)
            return false;

        long lastTick = Volatile.Read(ref _lastCapturePacketTick);
        if (lastTick > 0 && Environment.TickCount64 - lastTick > 8000)
            return false;

        return true;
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

    public void Start(string? inputDeviceId, string? outputVirtualSinkId, string? monitorHeadphonesId)
    {
        Stop();

        _inputDeviceId = inputDeviceId;
        _outputVirtualSinkId = outputVirtualSinkId;
        _monitorDeviceId = monitorHeadphonesId;
        _loopWrite = 0;
        _loopRead = 0;
        ActiveError = null;

        if (!PulseAudioSimpleInterop.IsPulseSimpleLibraryLoaded())
        {
            ActiveError = Loc.Get("err_mic_client");
            return;
        }

        if (string.IsNullOrWhiteSpace(_inputDeviceId))
        {
            ActiveError = Loc.Get("err_no_mic");
            return;
        }

        _running = true;

        _loopbackThread = new Thread(SpeakerMonitorLoopbackThread)
        {
            Name = "SoloVoice-Linux-SpeakerLoopback",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal
        };
        _loopbackThread.Start();

        _workerThread = new Thread(RealtimeAudioThread)
        {
            Name = "SoloVoice-Linux-PipeWire-Realtime",
            IsBackground = true,
            Priority = ThreadPriority.Highest
        };
        _workerThread.Start();
    }

    public void Stop()
    {
        _running = false;
        if (_workerThread is { IsAlive: true })
            _workerThread.Join(900);
        if (_loopbackThread is { IsAlive: true })
            _loopbackThread.Join(500);
        _workerThread = null;
        _loopbackThread = null;
    }

    private static IntPtr OpenPulseStream(string streamTitle, PaStreamDirection dir, string? deviceName, int latencySamples = 512)
    {
        var spec = new PaSampleSpec
        {
            format = PaSampleFormat.Float32LE,
            rate = TargetSampleRate,
            channels = 1
        };

        uint byteQuantum = (uint)(latencySamples * sizeof(float));
        var attr = new PaBufferAttr
        {
            maxlength = byteQuantum * 8,
            tlength = byteQuantum * 2,
            prebuf = unchecked((uint)-1),
            minreq = unchecked((uint)-1),
            fragsize = byteQuantum
        };

        string? targetDev = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName;
        return PulseAudioSimpleInterop.pa_simple_new(
            null,
            "SoloVoice AI",
            dir,
            targetDev,
            streamTitle,
            ref spec,
            IntPtr.Zero,
            ref attr,
            out _);
    }

    private unsafe void SpeakerMonitorLoopbackThread()
    {
        IntPtr loopHandle = IntPtr.Zero;
        string currentLoopDevice = "";
        float[] hopBuf = new float[HopSamples];

        try
        {
            while (_running)
            {
                bool aecWanted = _processor.IsSpeakerSuppressionEnabled && !_monitorEnabled && _clipSamples == null;
                string? spkSink = _monitorDeviceId;

                if (!aecWanted || string.IsNullOrWhiteSpace(spkSink) ||
                    string.Equals(spkSink, AudioDeviceManager.VirtualSinkName, StringComparison.OrdinalIgnoreCase))
                {
                    if (loopHandle != IntPtr.Zero)
                    {
                        PulseAudioSimpleInterop.pa_simple_free(loopHandle);
                        loopHandle = IntPtr.Zero;
                        currentLoopDevice = "";
                    }
                    _loopRead = _loopWrite;
                    Thread.Sleep(25);
                    continue;
                }

                string desiredMonitor = spkSink.EndsWith(".monitor", StringComparison.OrdinalIgnoreCase)
                    ? spkSink
                    : spkSink + ".monitor";

                if (loopHandle == IntPtr.Zero || !string.Equals(currentLoopDevice, desiredMonitor, StringComparison.Ordinal))
                {
                    if (loopHandle != IntPtr.Zero)
                        PulseAudioSimpleInterop.pa_simple_free(loopHandle);

                    loopHandle = OpenPulseStream("Speaker AEC Reference", PaStreamDirection.Record, desiredMonitor, HopSamples);
                    currentLoopDevice = desiredMonitor;
                    if (loopHandle == IntPtr.Zero)
                    {
                        Thread.Sleep(600);
                        continue;
                    }
                }

                int readRes;
                fixed (float* pDst = hopBuf)
                {
                    readRes = PulseAudioSimpleInterop.pa_simple_read(loopHandle, pDst, (nuint)(HopSamples * sizeof(float)), out _);
                }

                if (readRes < 0)
                {
                    PulseAudioSimpleInterop.pa_simple_free(loopHandle);
                    loopHandle = IntPtr.Zero;
                    Thread.Sleep(250);
                    continue;
                }

                int w = _loopWrite;
                for (int i = 0; i < HopSamples; i++)
                {
                    _loopRing[w & LoopRingMask] = hopBuf[i];
                    w++;
                }
                _loopWrite = w;
            }
        }
        catch { }
        finally
        {
            if (loopHandle != IntPtr.Zero)
                PulseAudioSimpleInterop.pa_simple_free(loopHandle);
        }
    }

    private unsafe void RealtimeAudioThread()
    {
        IntPtr capHandle = IntPtr.Zero;
        IntPtr virtualOutHandle = IntPtr.Zero;
        IntPtr monitorOutHandle = IntPtr.Zero;
        string openedMonitorId = "";

        float[] micHop = new float[HopSamples];
        float[] refHop = new float[HopSamples];
        float[] outHop = new float[HopSamples];
        float[] clipHop = new float[HopSamples];

        try
        {
            capHandle = OpenPulseStream("Microphone Input", PaStreamDirection.Record, _inputDeviceId, HopSamples);
            if (capHandle == IntPtr.Zero)
            {
                ActiveError = Loc.Get("err_open_mic");
                _running = false;
                return;
            }

            if (!string.IsNullOrWhiteSpace(_outputVirtualSinkId))
            {
                virtualOutHandle = OpenPulseStream("Isolated Voice Output", PaStreamDirection.Playback, _outputVirtualSinkId, HopSamples);
            }
            _isVirtualMicConnected = virtualOutHandle != IntPtr.Zero;
            Volatile.Write(ref _lastCapturePacketTick, Environment.TickCount64);
            long lastVirtRetryTick = Environment.TickCount64;

            int cpuCores = Math.Max(1, Environment.ProcessorCount);
            long windowStartStamp = Stopwatch.GetTimestamp();
            long dspTicksAccum = 0;
            float measuredCpuPercent = 0.18f;
            const float estimatedBaseLatencyMs = 18.5f;

            while (_running)
            {
                int readRes;
                fixed (float* pMic = micHop)
                {
                    readRes = PulseAudioSimpleInterop.pa_simple_read(capHandle, pMic, (nuint)(HopSamples * sizeof(float)), out _);
                }

                if (readRes < 0)
                {
                    ActiveError = Loc.Get("err_open_mic");
                    break;
                }

                long nowTick = Environment.TickCount64;
                Volatile.Write(ref _lastCapturePacketTick, nowTick);

                if (virtualOutHandle == IntPtr.Zero && !string.IsNullOrWhiteSpace(_outputVirtualSinkId) && nowTick - lastVirtRetryTick >= 1500)
                {
                    lastVirtRetryTick = nowTick;
                    virtualOutHandle = OpenPulseStream("Isolated Voice Output", PaStreamDirection.Playback, _outputVirtualSinkId, HopSamples);
                    _isVirtualMicConnected = virtualOutHandle != IntPtr.Zero;
                }

                bool needMonitor = _monitorEnabled || _clipSamples != null;
                string desiredMonDev = _monitorDeviceId ?? "";
                if (needMonitor && !string.IsNullOrWhiteSpace(desiredMonDev) && desiredMonDev != _outputVirtualSinkId)
                {
                    if (monitorOutHandle == IntPtr.Zero || openedMonitorId != desiredMonDev)
                    {
                        if (monitorOutHandle != IntPtr.Zero)
                            PulseAudioSimpleInterop.pa_simple_free(monitorOutHandle);
                        monitorOutHandle = OpenPulseStream("Headphone Sidetone", PaStreamDirection.Playback, desiredMonDev, HopSamples);
                        openedMonitorId = desiredMonDev;
                    }
                }
                else if (!needMonitor && monitorOutHandle != IntPtr.Zero)
                {
                    PulseAudioSimpleInterop.pa_simple_free(monitorOutHandle);
                    monitorOutHandle = IntPtr.Zero;
                    openedMonitorId = "";
                }

                // Align speaker loopback samples for AcousticEchoCanceller
                int availLoop = _loopWrite - _loopRead;
                if (!needMonitor && availLoop > 0)
                {
                    if (availLoop > HopSamples * 8)
                    {
                        _loopRead = _loopWrite - HopSamples * 2;
                        availLoop = HopSamples * 2;
                    }
                    int toCopy = Math.Min(HopSamples, availLoop);
                    int pad = HopSamples - toCopy;
                    if (pad > 0) Array.Clear(refHop, 0, pad);
                    int r = _loopRead;
                    for (int i = 0; i < toCopy; i++)
                        refHop[pad + i] = _loopRing[(r + i) & LoopRingMask];
                    _loopRead = r + toCopy;
                }
                else
                {
                    Array.Clear(refHop, 0, HopSamples);
                }

                long t0 = Stopwatch.GetTimestamp();
                _processor.Process(micHop, refHop, outHop, measuredCpuPercent, estimatedBaseLatencyMs, selfMonitoringActive: needMonitor);
                long t1 = Stopwatch.GetTimestamp();
                dspTicksAccum += (t1 - t0);

                long wallElapsed = t1 - windowStartStamp;
                if (wallElapsed >= Stopwatch.Frequency / 2)
                {
                    float rawCpu = (float)((double)dspTicksAccum / (wallElapsed * cpuCores) * 100.0);
                    measuredCpuPercent = Math.Clamp(rawCpu, 0.05f, 99f);
                    dspTicksAccum = 0;
                    windowStartStamp = t1;
                }

                if (virtualOutHandle != IntPtr.Zero)
                {
                    int wRes;
                    fixed (float* pOut = outHop)
                    {
                        wRes = PulseAudioSimpleInterop.pa_simple_write(virtualOutHandle, pOut, (nuint)(HopSamples * sizeof(float)), out _);
                    }
                    if (wRes < 0)
                    {
                        PulseAudioSimpleInterop.pa_simple_free(virtualOutHandle);
                        virtualOutHandle = IntPtr.Zero;
                        _isVirtualMicConnected = false;
                    }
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
                        int copy = Math.Min(HopSamples, remain);
                        Array.Copy(activeClip, pos, clipHop, 0, copy);
                        if (copy < HopSamples)
                            Array.Clear(clipHop, copy, HopSamples - copy);
                        _clipReadPos = pos + copy;
                        if (_clipReadPos >= activeClip.Length)
                            _clipSamples = null;

                        IntPtr targetPlay = monitorOutHandle != IntPtr.Zero ? monitorOutHandle : virtualOutHandle;
                        if (targetPlay != IntPtr.Zero)
                        {
                            fixed (float* pClip = clipHop)
                            {
                                PulseAudioSimpleInterop.pa_simple_write(targetPlay, pClip, (nuint)(HopSamples * sizeof(float)), out _);
                            }
                        }
                    }
                }
                else if (_monitorEnabled && monitorOutHandle != IntPtr.Zero)
                {
                    fixed (float* pMon = outHop)
                    {
                        if (PulseAudioSimpleInterop.pa_simple_write(monitorOutHandle, pMon, (nuint)(HopSamples * sizeof(float)), out _) < 0)
                        {
                            PulseAudioSimpleInterop.pa_simple_free(monitorOutHandle);
                            monitorOutHandle = IntPtr.Zero;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ActiveError = Loc.Fmt("err_stream_fmt", ex.Message);
        }
        finally
        {
            if (monitorOutHandle != IntPtr.Zero) PulseAudioSimpleInterop.pa_simple_free(monitorOutHandle);
            if (virtualOutHandle != IntPtr.Zero) PulseAudioSimpleInterop.pa_simple_free(virtualOutHandle);
            if (capHandle != IntPtr.Zero) PulseAudioSimpleInterop.pa_simple_free(capHandle);
            _isVirtualMicConnected = false;
            _running = false;
        }
    }

    public void Dispose()
    {
        Stop();
        _processor.Dispose();
    }
}
