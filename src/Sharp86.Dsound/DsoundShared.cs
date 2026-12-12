using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dsound;

/// <summary>Shared state, constants, COM objects and the software mixer of dsound.dll (no exports).</summary>
public static class DsoundShared
{
    public const string Dll = "dsound.dll";

    // HRESULTs
    public const uint DS_OK = 0, S_FALSE = 1, DSERR_INVALIDPARAM = 0x80070057, DSERR_NODRIVER = 0x88780078,
        DSERR_BADFORMAT = 0x88780064, DSERR_INVALIDCALL = 0x88780032, DSERR_CONTROLUNAVAIL = 0x8878001E,
        DSERR_NOAGGREGATION = 0x80040110, DSERR_ALREADYINITIALIZED = 0x887800AA, DSERR_UNSUPPORTED = 0x80004001,
        DSERR_OUTOFMEMORY = 0x8007000E, DSERR_GENERIC = 0x80004005, CLASS_E_CLASSNOTAVAILABLE = 0x80040111;

    // Buffer flags (DSBCAPS_*)
    public const uint DSBCAPS_PRIMARYBUFFER = 0x1, DSBCAPS_STATIC = 0x2, DSBCAPS_LOCSOFTWARE = 0x8, DSBCAPS_CTRL3D = 0x10,
        DSBCAPS_CTRLFREQUENCY = 0x20, DSBCAPS_CTRLPAN = 0x40, DSBCAPS_CTRLVOLUME = 0x80, DSBCAPS_CTRLPOSITIONNOTIFY = 0x100;
    public const uint DSBSTATUS_PLAYING = 1, DSBSTATUS_LOOPING = 4, DSBSTATUS_LOCSOFTWARE = 0x10;
    public const uint DSBPLAY_LOOPING = 1, DSBLOCK_FROMWRITECURSOR = 1, DSBLOCK_ENTIREBUFFER = 2;
    public const uint DSBPN_OFFSETSTOP = 0xFFFFFFFF;
    public const int DSBVOLUME_MIN = -10000, DSBVOLUME_MAX = 0, DSBPAN_LEFT = -10000, DSBPAN_RIGHT = 10000;
    public const uint DSBFREQUENCY_MIN = 100, DSBFREQUENCY_MAX = 200000;

    /// <summary>Format of the mixed output that goes to the host.</summary>
    public static readonly AudioFormat MixFormat = new(44100, 2, 16);

    /// <summary>GUID reported for the (single) sound device.</summary>
    public static readonly Guid DeviceGuid = new("5348ac86-0000-4d53-8a00-536861727038");

    public static void Trace(string message) { if (E.Options.Trace) E.Log("[dsound] " + message); }

    // ------------------------------------------------------------------ COM interfaces

    static readonly string[] IDirectSoundMethods = ["QueryInterface", "AddRef", "Release", "CreateSoundBuffer", "GetCaps",
        "DuplicateSoundBuffer", "SetCooperativeLevel", "Compact", "GetSpeakerConfig", "SetSpeakerConfig", "Initialize"];
    static readonly string[] IDirectSoundBufferMethods = ["QueryInterface", "AddRef", "Release", "GetCaps", "GetCurrentPosition",
        "GetFormat", "GetVolume", "GetPan", "GetFrequency", "GetStatus", "Initialize", "Lock", "Play", "SetCurrentPosition",
        "SetFormat", "SetVolume", "SetPan", "SetFrequency", "Stop", "Unlock", "Restore"];

    public static readonly ComInterface IDirectSound = new("IDirectSound", Dll, new("279AFA83-4981-11CE-A521-0020AF0BE560"), IDirectSoundMethods);
    public static readonly ComInterface IDirectSound8 = new("IDirectSound8", Dll, new("C50A7E93-F395-4834-9EF6-7FA99DE50966"), [.. IDirectSoundMethods, "VerifyCertification"]);
    public static readonly ComInterface IDirectSoundBuffer = new("IDirectSoundBuffer", Dll, new("279AFA85-4981-11CE-A521-0020AF0BE560"), IDirectSoundBufferMethods);
    public static readonly ComInterface IDirectSoundBuffer8 = new("IDirectSoundBuffer8", Dll, new("6825A449-7524-4D82-920F-50E36AB3AB1E"), [.. IDirectSoundBufferMethods, "SetFX", "AcquireResources", "GetObjectInPath"]);
    public static readonly ComInterface IDirectSoundNotify = new("IDirectSoundNotify", Dll, new("B0210783-89CD-11D0-AF08-00A0C925CD16"), ["QueryInterface", "AddRef", "Release", "SetNotificationPositions"]);
    public static readonly ComInterface IDirectSound3DListener = new("IDirectSound3DListener", Dll, new("279AFA84-4981-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetAllParameters", "GetDistanceFactor", "GetDopplerFactor", "GetOrientation", "GetPosition",
         "GetRolloffFactor", "GetVelocity", "SetAllParameters", "SetDistanceFactor", "SetDopplerFactor", "SetOrientation", "SetPosition",
         "SetRolloffFactor", "SetVelocity", "CommitDeferredSettings"]);
    public static readonly ComInterface IDirectSound3DBuffer = new("IDirectSound3DBuffer", Dll, new("279AFA86-4981-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetAllParameters", "GetConeAngles", "GetConeOrientation", "GetConeOutsideVolume",
         "GetMaxDistance", "GetMinDistance", "GetMode", "GetPosition", "GetVelocity", "SetAllParameters", "SetConeAngles",
         "SetConeOrientation", "SetConeOutsideVolume", "SetMaxDistance", "SetMinDistance", "SetMode", "SetPosition", "SetVelocity"]);

    static readonly ComInterface[] All = [IDirectSound, IDirectSound8, IDirectSoundBuffer, IDirectSoundBuffer8, IDirectSoundNotify, IDirectSound3DListener, IDirectSound3DBuffer];

    public static void DefineInterfaces() { foreach (var i in All) E.Com.Define(i); }

    // ------------------------------------------------------------------ device object (IDirectSound / IDirectSound8)

    public sealed class SoundDevice : ComObject
    {
        public bool Is8;
        public uint CooperativeLevel;
        public uint SpeakerConfig = 0x00000004; // DSSPEAKER_STEREO
        public SoundBuffer? Primary;

        public override string? InterfaceFor(Guid iid) =>
            iid == IDirectSound.Iid ? "IDirectSound" : iid == IDirectSound8.Iid ? "IDirectSound8" : null;

        public override void OnFinalRelease()
        {
            Trace("device released");
            Mixer.Instance.StopAll();
        }
    }

    // ------------------------------------------------------------------ buffer object

    /// <summary>A sound buffer. The audio data lives in guest memory, so Lock simply returns pointers into it.</summary>
    public sealed class SoundBuffer : ComObject
    {
        public required SoundDevice Device;
        public uint Flags;
        public uint Memory;              // guest address of the data
        public uint Size;                // in bytes
        public AudioFormat Format;
        public uint Frequency;           // current sample rate
        public int Volume, Pan;
        public bool Playing, Looping;
        /// <summary>All data has been mixed, but the end is not audible yet (still Playing until then).</summary>
        public bool Draining;
        /// <summary>Incremented by Play/Stop so that scheduled events of an earlier run are ignored.</summary>
        public int Generation;
        public double Position;          // read position in frames (fractional while resampling)
        public List<(uint offset, uint ev)> Notifications = [];
        public bool IsPrimary => (Flags & DSBCAPS_PRIMARYBUFFER) != 0;
        public uint Frames => Size / (uint)Math.Max(Format.BlockAlign, 1);

        // 3D parameters (stored and returned, not used for mixing)
        public float[] Position3D = [0, 0, 0], Velocity3D = [0, 0, 0], ConeOrientation = [0, 0, 1];
        public float MinDistance = 1, MaxDistance = 1e9f;
        public uint InsideCone = 360, OutsideCone = 360, Mode;
        public int ConeOutsideVolume;
        // listener (primary buffer only)
        public float[] Front = [0, 0, 1], Top = [0, 1, 0];
        public float DistanceFactor = 1, DopplerFactor = 1, RolloffFactor = 1;

        public override string? InterfaceFor(Guid iid)
        {
            if (iid == IDirectSoundBuffer.Iid) return "IDirectSoundBuffer";
            if (iid == IDirectSoundBuffer8.Iid && Device.Is8 && !IsPrimary) return "IDirectSoundBuffer8";
            if (iid == IDirectSoundNotify.Iid && (Flags & DSBCAPS_CTRLPOSITIONNOTIFY) != 0) return "IDirectSoundNotify";
            if (iid == IDirectSound3DListener.Iid && IsPrimary && (Flags & DSBCAPS_CTRL3D) != 0) return "IDirectSound3DListener";
            if (iid == IDirectSound3DBuffer.Iid && !IsPrimary && (Flags & DSBCAPS_CTRL3D) != 0) return "IDirectSound3DBuffer";
            return null;
        }

        public override void OnFinalRelease()
        {
            Playing = false;
            Mixer.Instance.Remove(this);
            if (IsPrimary) Device.Primary = null;
            else if (!SharedMemory) E.ProcessHeap.Free(Memory);
        }

        /// <summary>True for duplicates created with DuplicateSoundBuffer (they share the memory of the original).</summary>
        public bool SharedMemory;

        /// <summary>Byte offset of the mixer's read position (= DirectSound's write cursor).</summary>
        public uint WriteCursor => (uint)((long)Position * Format.BlockAlign % Math.Max(Size, 1));

        /// <summary>Byte offset of the audible position: the read position minus what is still queued at the host.</summary>
        public uint PlayCursor
        {
            get
            {
                if (!Playing) return WriteCursor;
                if (Draining) return Size == 0 ? 0 : (uint)Math.Max(0, (long)Size - (long)(Mixer.Instance.QueuedSeconds * Frequency) * Format.BlockAlign) % Size;
                double queuedSeconds = Mixer.Instance.QueuedSeconds;
                long back = (long)(queuedSeconds * Frequency) * Format.BlockAlign;
                long play = (long)Position * Format.BlockAlign - back;
                if (play < 0) play = Looping ? (play % Size + Size) % Size : 0;
                return (uint)(play % Math.Max(Size, 1));
            }
        }

        public void Stop()
        {
            Generation++;
            Draining = false;
            if (!Playing) return;
            Playing = false;
            Signal(DSBPN_OFFSETSTOP);
        }

        public void Signal(uint offset)
        {
            foreach (var (o, ev) in Notifications)
                if (o == offset && E.Handles.Get(ev) is EventObject e) e.Signaled = true;
        }

        /// <summary>
        /// Schedules the notification events for offsets in the byte range (from, to] (wrapping around the
        /// buffer end). They fire when that part becomes audible, i.e. after the audio queued at the host.
        /// </summary>
        public void SignalRange(long from, long to, double baseDelay, double bytesPerSecond)
        {
            if (Notifications.Count == 0) return;
            foreach (var (o, ev) in Notifications)
            {
                if (o == DSBPN_OFFSETSTOP) continue;
                bool hit = from <= to ? o > from && o <= to : o > from || o <= to;
                if (!hit) continue;
                long distance = o >= from ? o - from : Size - from + o;
                int gen = Generation;
                Mixer.Instance.Schedule(baseDelay + distance / bytesPerSecond, () =>
                {
                    if (gen == Generation && E.Handles.Get(ev) is EventObject e) e.Signaled = true;
                });
            }
        }

        /// <summary>Reads one frame (left/right as -1…1) at the given frame index.</summary>
        public (float l, float r) ReadFrame(uint frame)
        {
            uint p = Memory + frame * (uint)Format.BlockAlign;
            float Sample(uint a) => Format.IsFloat ? BitConverter.UInt32BitsToSingle(M.Read32(a))
                : Format.BitsPerSample == 8 ? (M.Read8(a) - 128) / 128f : (short)M.Read16(a) / 32768f;
            if (Format.Channels == 1) { float v = Sample(p); return (v, v); }
            int bytes = Format.BitsPerSample / 8;
            return (Sample(p), Sample(p + (uint)bytes));
        }
    }

    public static float DbToGain(int hundredthsDb) => hundredthsDb <= DSBVOLUME_MIN ? 0 : MathF.Pow(10, hundredthsDb / 2000f);

    // ------------------------------------------------------------------ software mixer

    /// <summary>
    /// Mixes all playing secondary buffers (resampling, volume, pan) into one 44.1 kHz 16-bit stereo host
    /// stream and keeps about 60 ms queued. It runs as an async source of the emulator.
    /// </summary>
    public sealed class Mixer : IAsyncSource
    {
        public static readonly Mixer Instance = new();
        const double TargetLatency = 0.06;   // seconds queued at the host
        const int ChunkFrames = 441;          // 10 ms per mixing step

        IAudioStream? _out;
        readonly List<SoundBuffer> _buffers = [];
        public int MasterVolume;              // volume of the primary buffer
        public int MasterPan;

        public bool Open()
        {
            if (_out != null) return true;
            _out = E.Host.Audio.OpenStream(MixFormat);
            return _out != null;
        }

        public void Add(SoundBuffer b) { if (!_buffers.Contains(b)) _buffers.Add(b); E.Async.Register(this); }
        public void Remove(SoundBuffer b) => _buffers.Remove(b);
        public void StopAll() { foreach (var b in _buffers) b.Playing = false; _buffers.Clear(); }

        public double QueuedSeconds => _out == null ? 0 : (_out.SubmittedBytes - _out.PlayedBytes) / (double)MixFormat.BytesPerSecond;

        // Events that must happen when audio becomes audible (notifications, end of a one-shot buffer)
        readonly List<(long due, Action action)> _scheduled = [];
        static long NowMs => Environment.TickCount64;

        public void Schedule(double delaySeconds, Action action) =>
            _scheduled.Add((NowMs + (long)Math.Round(delaySeconds * 1000), action));

        bool Mixing => _buffers.Any(b => b.Playing && !b.Draining);

        public bool HasDueWork =>
            _out != null && ((Mixing && QueuedSeconds < TargetLatency) || _scheduled.Any(s => s.due <= NowMs));

        public void Poll()
        {
            if (_out == null) return;
            int guard = 0;
            while (QueuedSeconds < TargetLatency && Mixing && guard++ < 50) MixChunk();
            long now = NowMs;
            var due = _scheduled.Where(s => s.due <= now).OrderBy(s => s.due).ToList();
            _scheduled.RemoveAll(s => s.due <= now);
            foreach (var (_, action) in due) action();
        }

        void MixChunk()
        {
            var left = new float[ChunkFrames];
            var right = new float[ChunkFrames];
            float masterGain = DbToGain(MasterVolume);
            double queued = QueuedSeconds;
            foreach (var b in _buffers.ToArray())
            {
                if (!b.Playing || b.Draining || b.IsPrimary || b.Frames == 0) continue;
                float gain = DbToGain(b.Volume) * masterGain;
                float gl = gain * (b.Pan > 0 ? DbToGain(-b.Pan) : 1), gr = gain * (b.Pan < 0 ? DbToGain(b.Pan) : 1);
                double step = b.Frequency / (double)MixFormat.SampleRate;
                long startByte = (long)b.Position * b.Format.BlockAlign;
                bool ended = false;
                for (int i = 0; i < ChunkFrames; i++)
                {
                    uint frame = (uint)b.Position;
                    if (frame >= b.Frames)
                    {
                        if (b.Looping) { b.Position -= b.Frames; frame = (uint)b.Position; }
                        else { ended = true; break; }
                    }
                    var (l, r) = b.ReadFrame(frame);
                    left[i] += l * gl;
                    right[i] += r * gr;
                    b.Position += step;
                }
                if (b.Looping && b.Position >= b.Frames) b.Position -= b.Frames;
                double bytesPerSecond = b.Frequency * (double)b.Format.BlockAlign;
                long endByte = ended ? b.Size : (long)b.Position * b.Format.BlockAlign;
                b.SignalRange(startByte, endByte, queued, bytesPerSecond);
                if (ended)
                {
                    // The buffer stays "playing" until its last sample is audible
                    b.Draining = true;
                    int gen = b.Generation;
                    Schedule(queued + (b.Size - startByte) / bytesPerSecond, () =>
                    {
                        if (gen != b.Generation) return;
                        b.Position = 0;
                        b.Stop();
                    });
                }
            }
            var pcm = new byte[ChunkFrames * 4];
            for (int i = 0; i < ChunkFrames; i++)
            {
                BitConverter.TryWriteBytes(pcm.AsSpan(i * 4), (short)Math.Clamp(left[i] * 32767f, -32768f, 32767f));
                BitConverter.TryWriteBytes(pcm.AsSpan(i * 4 + 2), (short)Math.Clamp(right[i] * 32767f, -32768f, 32767f));
            }
            _out!.Submit(pcm);
        }
    }

    // ------------------------------------------------------------------ helpers

    public static SoundDevice? Device(uint self) => E.Com.Get<SoundDevice>(self);
    public static SoundBuffer? Buffer(uint self) => E.Com.Get<SoundBuffer>(self);

    /// <summary>Reads a WAVEFORMATEX for a sound buffer (8/16-bit PCM, 32-bit float; 1 or 2 channels).</summary>
    public static AudioFormat? ReadFormat(uint p)
    {
        if (p == 0) return null;
        ushort tag = M.Read16(p);
        int ch = M.Read16(p + 2), rate = (int)M.Read32(p + 4), bits = M.Read16(p + 14);
        bool isFloat = tag == 3 || (tag == 0xFFFE && M.Read16(p + 16) >= 22 && M.Read32(p + 24) == 3);
        if (tag != 1 && tag != 3 && tag != 0xFFFE) return null;
        if (ch is < 1 or > 2 || rate < DSBFREQUENCY_MIN || rate > DSBFREQUENCY_MAX) return null;
        if (isFloat ? bits != 32 : bits is not (8 or 16)) return null;
        return new AudioFormat(rate, ch, bits, isFloat);
    }

    public static void WriteFormat(uint p, AudioFormat f)
    {
        M.Write16(p, (ushort)(f.IsFloat ? 3 : 1)); M.Write16(p + 2, (ushort)f.Channels); M.Write32(p + 4, (uint)f.SampleRate);
        M.Write32(p + 8, (uint)f.BytesPerSecond); M.Write16(p + 12, (ushort)f.BlockAlign); M.Write16(p + 14, (ushort)f.BitsPerSample);
        M.Write16(p + 16, 0);
    }

    public static float ReadFloat(uint p) => BitConverter.UInt32BitsToSingle(M.Read32(p));
    public static void WriteFloat(uint p, float v) => M.Write32(p, BitConverter.SingleToUInt32Bits(v));
    public static void WriteVector(uint p, float[] v) { for (int i = 0; i < 3; i++) WriteFloat(p + (uint)i * 4, v[i]); }

    /// <summary>Creates a buffer object as described by DSBUFFERDESC.</summary>
    public static uint CreateBuffer(SoundDevice dev, uint desc, uint ppBuffer)
    {
        uint size = M.Read32(desc);
        if (size < 20) return DSERR_INVALIDPARAM;
        uint flags = M.Read32(desc + 4), bytes = M.Read32(desc + 8), pwfx = M.Read32(desc + 16);
        if ((flags & DSBCAPS_PRIMARYBUFFER) != 0)
        {
            if (bytes != 0 || pwfx != 0) return DSERR_INVALIDPARAM;
            if (dev.Primary != null)
            {
                dev.Primary.RefCount++;
                M.Write32(ppBuffer, dev.Primary.Pointers["IDirectSoundBuffer"]);
                return DS_OK;
            }
            var prim = new SoundBuffer { Device = dev, Flags = flags | DSBCAPS_LOCSOFTWARE, Format = new AudioFormat(22050, 2, 8), Frequency = 22050 };
            prim.Size = 16384;
            prim.Memory = E.ProcessHeap.Alloc(prim.Size, true);
            dev.Primary = prim;
            M.Write32(ppBuffer, E.Com.Expose(prim, "IDirectSoundBuffer"));
            Trace("primary buffer created");
            return DS_OK;
        }
        var format = ReadFormat(pwfx);
        if (format == null) return DSERR_BADFORMAT;
        if (bytes < 4 || bytes > 0x0FFFFFFF) return DSERR_INVALIDPARAM;
        bytes -= bytes % (uint)format.Value.BlockAlign;
        var b = new SoundBuffer
        {
            Device = dev, Flags = flags | DSBCAPS_LOCSOFTWARE, Format = format.Value, Size = bytes,
            Frequency = (uint)format.Value.SampleRate, Memory = E.ProcessHeap.Alloc(bytes, true),
        };
        if (b.Memory == 0) return DSERR_OUTOFMEMORY;
        // silence: 8-bit PCM is unsigned
        if (format.Value.BitsPerSample == 8) M.Fill(b.Memory, 0x80, bytes);
        M.Write32(ppBuffer, E.Com.Expose(b, "IDirectSoundBuffer"));
        Trace($"buffer created: {bytes} bytes, {format.Value}, flags 0x{flags:X}");
        return DS_OK;
    }

    /// <summary>Common part of DirectSoundCreate and DirectSoundCreate8.</summary>
    public static uint CreateDevice(uint guid, uint ppDs, uint outer, bool is8)
    {
        if (ppDs == 0) return DSERR_INVALIDPARAM;
        M.Write32(ppDs, 0);
        if (outer != 0) return DSERR_NOAGGREGATION;
        if (guid != 0)
        {
            var g = ComRegistry.ReadGuid(guid);
            // DSDEVID_DefaultPlayback / DefaultVoicePlayback, or our own device
            if (g != DeviceGuid && g != new Guid("DEF00000-9C6D-47ED-AAF1-4DDA8F2B5C03") && g != new Guid("DEF00002-9C6D-47ED-AAF1-4DDA8F2B5C03"))
                return DSERR_NODRIVER;
        }
        if (!E.Host.Audio.HasOutputDevice || !Mixer.Instance.Open()) return DSERR_NODRIVER;
        DefineInterfaces();
        var dev = new SoundDevice { Is8 = is8 };
        M.Write32(ppDs, E.Com.Expose(dev, is8 ? "IDirectSound8" : "IDirectSound"));
        Trace($"device created ({E.Host.Name})");
        return DS_OK;
    }

    /// <summary>Calls a DSEnumCallback(A/W) for the primary driver and the single device.</summary>
    public static uint Enumerate(uint callback, uint context, bool wide)
    {
        if (callback == 0) return DSERR_INVALIDPARAM;
        if (!E.Host.Audio.HasOutputDevice) return DS_OK;
        uint guid = E.ProcessHeap.Alloc(16);
        ComRegistry.WriteGuid(guid, DeviceGuid);
        uint Str(string s) => wide ? E.AllocUtf16(s) : E.AllocAnsi(s);
        uint empty = Str("");
        if (E.CallGuest(callback, 0, Str("Primary Sound Driver"), empty, context) == 0) return DS_OK;
        E.CallGuest(callback, guid, Str("Sharp86 Audio Output"), Str("sharp86.drv"), context);
        return DS_OK;
    }
}
