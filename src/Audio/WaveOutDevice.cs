using System.Runtime.InteropServices;

namespace MirrorWorld.Audio;

public sealed class WaveOutDevice : IDisposable
{
    private const int SampleRate = 44100;
    private const int BufferCount = 3;
    private const int SamplesPerBuffer = 2048;
    private const uint WaveMapper = 0xFFFFFFFF;
    private const uint WhdrDone = 0x00000001;

    private readonly AudioMixer _mixer;
    private readonly nint _handle;
    private readonly short[][] _pcmBuffers = new short[BufferCount][];
    private readonly GCHandle[] _dataPins = new GCHandle[BufferCount];
    private readonly nint[] _headerPtrs = new nint[BufferCount];
    private readonly Thread? _thread;
    private volatile bool _running;
    private bool _disposed;

    public WaveOutDevice(AudioMixer mixer)
    {
        _mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            var format = new WaveFormatEx
            {
                wFormatTag = 1,
                nChannels = 1,
                nSamplesPerSec = SampleRate,
                nAvgBytesPerSec = SampleRate * 2,
                nBlockAlign = 2,
                wBitsPerSample = 16,
                cbSize = 0
            };

            if (waveOutOpen(out _handle, WaveMapper, ref format, 0, 0, 0) != 0 || _handle == 0)
            {
                return;
            }

            InitializeBuffers();
            _running = true;
            _thread = new Thread(StreamLoop) { IsBackground = true, Name = "MirrorWorld.Audio" };
            _thread.Start();
            IsAvailable = true;
        }
        catch
        {
            CleanupNative();
        }
    }

    public bool IsAvailable { get; private set; }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _running = false;
        _thread?.Join(250);
        CleanupNative();
        _disposed = true;
    }

    private void InitializeBuffers()
    {
        int headerSize = Marshal.SizeOf<WaveHdr>();
        int byteCount = SamplesPerBuffer * sizeof(short);

        for (int i = 0; i < BufferCount; i++)
        {
            _pcmBuffers[i] = new short[SamplesPerBuffer];
            _dataPins[i] = GCHandle.Alloc(_pcmBuffers[i], GCHandleType.Pinned);
            _headerPtrs[i] = Marshal.AllocHGlobal(headerSize);

            var hdr = new WaveHdr
            {
                lpData = _dataPins[i].AddrOfPinnedObject(),
                dwBufferLength = (uint)byteCount,
                dwFlags = WhdrDone
            };
            Marshal.StructureToPtr(hdr, _headerPtrs[i], false);
        }
    }

    private void StreamLoop()
    {
        int index = 0;
        int headerSize = Marshal.SizeOf<WaveHdr>();

        while (_running && _handle != 0)
        {
            nint hdrPtr = _headerPtrs[index];
            var hdr = Marshal.PtrToStructure<WaveHdr>(hdrPtr);
            if ((hdr.dwFlags & WhdrDone) != 0)
            {
                waveOutUnprepareHeader(_handle, hdrPtr, (uint)headerSize);
                _mixer.MixInto(_pcmBuffers[index]);
                hdr.dwFlags = 0;
                Marshal.StructureToPtr(hdr, hdrPtr, false);
                waveOutPrepareHeader(_handle, hdrPtr, (uint)headerSize);
                waveOutWrite(_handle, hdrPtr, (uint)headerSize);
                index = (index + 1) % BufferCount;
            }
            else
            {
                Thread.Sleep(5);
            }
        }
    }

    private void CleanupNative()
    {
        int headerSize = Marshal.SizeOf<WaveHdr>();
        if (_handle != 0)
        {
            waveOutReset(_handle);
        }

        for (int i = 0; i < BufferCount; i++)
        {
            if (_handle != 0 && _headerPtrs[i] != 0)
            {
                waveOutUnprepareHeader(_handle, _headerPtrs[i], (uint)headerSize);
            }
            if (_headerPtrs[i] != 0)
            {
                Marshal.FreeHGlobal(_headerPtrs[i]);
                _headerPtrs[i] = 0;
            }
            if (_dataPins[i].IsAllocated)
            {
                _dataPins[i].Free();
            }
        }

        if (_handle != 0)
        {
            waveOutClose(_handle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormatEx
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHdr
    {
        public nint lpData;
        public uint dwBufferLength;
        public uint dwBytesRecorded;
        public nint dwUser;
        public uint dwFlags;
        public uint dwLoops;
        public nint lpNext;
        public nint reserved;
    }

    [DllImport("winmm.dll")]
    private static extern uint waveOutOpen(out nint phwo, uint uDeviceID, ref WaveFormatEx pwfx, nint dwCallback, nint dwInstance, uint fdwOpen);
    [DllImport("winmm.dll")]
    private static extern uint waveOutPrepareHeader(nint hwo, nint pwh, uint cbwh);
    [DllImport("winmm.dll")]
    private static extern uint waveOutWrite(nint hwo, nint pwh, uint cbwh);
    [DllImport("winmm.dll")]
    private static extern uint waveOutUnprepareHeader(nint hwo, nint pwh, uint cbwh);
    [DllImport("winmm.dll")]
    private static extern uint waveOutReset(nint hwo);
    [DllImport("winmm.dll")]
    private static extern uint waveOutClose(nint hwo);
}
