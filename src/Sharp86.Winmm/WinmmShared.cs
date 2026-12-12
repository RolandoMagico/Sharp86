using System.Diagnostics;
using System.Text;
using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winmm;

/// <summary>Shared state, constants and helpers of the winmm.dll implementation (no exports).</summary>
public static class WinmmShared
{
    // MMRESULT values
    public const uint MMSYSERR_NOERROR = 0, MMSYSERR_ERROR = 1, MMSYSERR_BADDEVICEID = 2, MMSYSERR_INVALHANDLE = 5,
        MMSYSERR_NODRIVER = 6, MMSYSERR_NOMEM = 7, MMSYSERR_NOTSUPPORTED = 8, MMSYSERR_INVALFLAG = 10,
        MMSYSERR_INVALPARAM = 11, WAVERR_BADFORMAT = 32, WAVERR_STILLPLAYING = 33, WAVERR_UNPREPARED = 34,
        TIMERR_NOCANDO = 97, JOYERR_PARMS = 165, JOYERR_NOCANDO = 166, JOYERR_UNPLUGGED = 167,
        MCIERR_DEVICE_NOT_INSTALLED = 306, MMIOERR_FILENOTFOUND = 257, MMIOERR_CANNOTOPEN = 259,
        MMIOERR_CANNOTREAD = 261, MMIOERR_CANNOTWRITE = 262, MMIOERR_CANNOTSEEK = 263,
        MMIOERR_CANNOTEXPAND = 264, MMIOERR_CHUNKNOTFOUND = 265, MMIOERR_UNBUFFERED = 266;

    // waveOut
    public const uint WAVE_MAPPER = 0xFFFFFFFF, WAVE_FORMAT_QUERY = 1;
    public const uint CALLBACK_TYPEMASK = 0x70000, CALLBACK_NULL = 0, CALLBACK_WINDOW = 0x10000,
        CALLBACK_THREAD = 0x20000, CALLBACK_FUNCTION = 0x30000, CALLBACK_EVENT = 0x50000;
    public const uint WOM_OPEN = 0x3BB, WOM_CLOSE = 0x3BC, WOM_DONE = 0x3BD;
    public const uint WHDR_DONE = 1, WHDR_PREPARED = 2, WHDR_BEGINLOOP = 4, WHDR_ENDLOOP = 8, WHDR_INQUEUE = 0x10;
    public const uint TIME_MS = 1, TIME_SAMPLES = 2, TIME_BYTES = 4;

    // PlaySound
    public const uint SND_ASYNC = 0x1, SND_NODEFAULT = 0x2, SND_MEMORY = 0x4, SND_LOOP = 0x8, SND_NOSTOP = 0x10,
        SND_PURGE = 0x40, SND_ALIAS = 0x10000, SND_FILENAME = 0x20000, SND_RESOURCE = 0x40004, SND_ALIAS_ID = 0x110000;

    // mmio
    public const uint MMIO_RWMODE = 3, MMIO_WRITE = 1, MMIO_READWRITE = 2, MMIO_CREATE = 0x1000, MMIO_PARSE = 0x100,
        MMIO_DELETE = 0x200, MMIO_EXIST = 0x4000, MMIO_FINDCHUNK = 0x10, MMIO_FINDRIFF = 0x20, MMIO_FINDLIST = 0x40,
        MMIO_CREATERIFF = 0x20, MMIO_CREATELIST = 0x40, MMIO_DIRTY = 0x10000000, MMIO_TOUPPER = 0x10;
    public static readonly uint FOURCC_RIFF = FourCC("RIFF"), FOURCC_LIST = FourCC("LIST"), FOURCC_MEM = FourCC("MEM ");

    public static uint FourCC(string s) => (uint)(s[0] | s[1] << 8 | s[2] << 16 | s[3] << 24);

    public static void Trace(string message) { if (E.Options.Trace) E.Log("[winmm] " + message); }

    public static IHostAudio Audio => E.Host.Audio;

    // ------------------------------------------------------------------ callbacks

    /// <summary>
    /// Delivers a driver notification (WOM_*, timer) according to the callback type chosen by the program.
    /// Window and thread callbacks need a message queue, which Sharp86 does not have yet; they are ignored.
    /// </summary>
    public static void Notify(uint flags, uint callback, uint handle, uint msg, uint instance, uint p1, uint p2)
    {
        switch (flags & CALLBACK_TYPEMASK)
        {
            case CALLBACK_FUNCTION when callback != 0:
                E.CallGuest(callback, handle, msg, instance, p1, p2);
                break;
            case CALLBACK_EVENT when E.Handles.Get(callback) is EventObject ev:
                ev.Signaled = true;
                break;
            case CALLBACK_WINDOW or CALLBACK_THREAD:
                Trace($"notification 0x{msg:X} for window/thread callback ignored (no message queue)");
                break;
        }
    }

    // ------------------------------------------------------------------ waveOut

    /// <summary>An open waveOut device: forwards PCM blocks to a host stream and reports finished blocks.</summary>
    public sealed class WaveOutDevice(IAudioStream stream, uint flags, uint callback, uint instance) : IAsyncSource
    {
        public uint Handle;
        public IAudioStream Stream { get; } = stream;
        public uint Flags { get; } = flags;
        public uint Callback { get; } = callback;
        public uint Instance { get; } = instance;
        public readonly Queue<(uint header, long end)> Pending = new();

        public bool HasDueWork => Pending.Count > 0 && Pending.Peek().end <= Stream.PlayedBytes;

        public void Poll()
        {
            long played = Stream.PlayedBytes;
            while (Pending.Count > 0 && Pending.Peek().end <= played) Complete(Pending.Dequeue().header);
        }

        /// <summary>Marks a header as done and sends WOM_DONE.</summary>
        public void Complete(uint header)
        {
            M.Write32(header + 16, (M.Read32(header + 16) & ~WHDR_INQUEUE) | WHDR_DONE);
            Notify(Flags, Callback, Handle, WOM_DONE, Instance, header, 0);
        }
    }

    public static WaveOutDevice? WaveOut(uint h) => E.Handles.Get<WaveOutDevice>(h);

    /// <summary>Reads a WAVEFORMATEX; null if the format is not PCM/float.</summary>
    public static AudioFormat? ReadFormat(uint p)
    {
        if (p == 0) return null;
        ushort tag = M.Read16(p);
        int channels = M.Read16(p + 2), rate = (int)M.Read32(p + 4), bits = M.Read16(p + 14);
        bool isFloat = tag == 3;
        if (tag == 0xFFFE && M.Read16(p + 16) >= 22) // WAVE_FORMAT_EXTENSIBLE: first DWORD of the sub-format GUID
        {
            uint sub = M.Read32(p + 24);
            if (sub == 3) isFloat = true; else if (sub != 1) return null;
        }
        else if (tag != 1 && tag != 3) return null;
        if (channels is < 1 or > 8 || rate is < 1000 or > 384000) return null;
        if (isFloat ? bits != 32 : bits is not (8 or 16 or 24 or 32)) return null;
        return new AudioFormat(rate, channels, bits, isFloat);
    }

    public static (float, float) MasterVolume = (1, 1);

    public static uint EncodeVolume((float l, float r) v) => (uint)(v.l * 0xFFFF) | (uint)(v.r * 0xFFFF) << 16;
    public static (float, float) DecodeVolume(uint v) => ((v & 0xFFFF) / 65535f, (v >> 16) / 65535f);

    /// <summary>Writes an MMTIME structure for a byte position.</summary>
    public static void WriteTime(uint pmmt, long bytes, AudioFormat fmt)
    {
        uint type = M.Read32(pmmt);
        switch (type)
        {
            case TIME_MS: M.Write32(pmmt + 4, (uint)(bytes * 1000 / Math.Max(fmt.BytesPerSecond, 1))); break;
            case TIME_SAMPLES: M.Write32(pmmt + 4, (uint)(bytes / Math.Max(fmt.BlockAlign, 1))); break;
            default: M.Write32(pmmt, TIME_BYTES); M.Write32(pmmt + 4, (uint)bytes); break;
        }
    }

    // ------------------------------------------------------------------ device capabilities

    /// <summary>Writes WAVEOUTCAPS (A: 52 bytes, W: 84 bytes), cut to the size given by the program.</summary>
    public static void WriteWaveOutCaps(uint p, uint size, bool wide)
    {
        int nameBytes = wide ? 64 : 32;
        var buf = new byte[8 + nameBytes + 12];
        BitConverter.GetBytes((ushort)1).CopyTo(buf, 0);       // wMid: MM_MICROSOFT
        BitConverter.GetBytes((ushort)2).CopyTo(buf, 2);       // wPid: MM_WAVE_MAPPER
        BitConverter.GetBytes(0x0100u).CopyTo(buf, 4);         // vDriverVersion
        var name = wide ? Encoding.Unicode.GetBytes("Sharp86 Audio Output") : Encoding.ASCII.GetBytes("Sharp86 Audio Output");
        name.CopyTo(buf, 8);
        BitConverter.GetBytes(0x000FFFFFu).CopyTo(buf, 8 + nameBytes);     // dwFormats: all WAVE_FORMAT_* flags
        BitConverter.GetBytes((ushort)2).CopyTo(buf, 8 + nameBytes + 4);   // wChannels
        BitConverter.GetBytes(0x0Cu).CopyTo(buf, 8 + nameBytes + 8);       // dwSupport: VOLUME | LRVOLUME
        M.Write(p, buf.AsSpan(0, (int)Math.Min(size, (uint)buf.Length)));
    }

    // ------------------------------------------------------------------ error texts

    public static string ErrorText(uint code) => code switch
    {
        MMSYSERR_NOERROR => "The command completed successfully.",
        MMSYSERR_ERROR => "Unspecified error.",
        MMSYSERR_BADDEVICEID => "The device ID is out of range.",
        MMSYSERR_INVALHANDLE => "The specified device handle is invalid.",
        MMSYSERR_NODRIVER => "There is no driver installed on your system.",
        MMSYSERR_NOMEM => "There is not enough memory available for this task.",
        MMSYSERR_NOTSUPPORTED => "This function is not supported.",
        MMSYSERR_INVALFLAG => "An invalid flag was passed to a system function.",
        MMSYSERR_INVALPARAM => "An invalid parameter was passed to a system function.",
        WAVERR_BADFORMAT => "The specified format is not supported or cannot be translated.",
        WAVERR_STILLPLAYING => "Cannot perform this operation while media data is still playing.",
        WAVERR_UNPREPARED => "The wave header was not prepared.",
        MCIERR_DEVICE_NOT_INSTALLED => "The specified device is not installed on the system.",
        _ => $"Multimedia error {code}.",
    };

    /// <summary>Copies an error text into an ANSI or UTF-16 buffer (size in characters).</summary>
    public static uint ErrorTextOut(uint code, uint buf, uint size, bool wide)
    {
        if (buf == 0 || size == 0) return MMSYSERR_INVALPARAM;
        string t = ErrorText(code);
        if (t.Length >= size) t = t[..((int)size - 1)];
        if (wide) M.WriteUtf16(buf, t); else E.WriteAnsiString(buf, t);
        return MMSYSERR_NOERROR;
    }

    // ------------------------------------------------------------------ multimedia timers

    public sealed class MmTimer
    {
        public uint Id, Delay, Callback, User, Flags;
        public long NextDue;
        public bool Periodic => (Flags & 1) != 0;
    }

    /// <summary>All active timeSetEvent timers; delivered by the emulator's async scheduler.</summary>
    public sealed class TimerQueue : IAsyncSource
    {
        public readonly Dictionary<uint, MmTimer> Timers = new();
        public uint NextId = 1;
        public static long Now => Environment.TickCount64;

        public bool HasDueWork { get { long now = Now; foreach (var t in Timers.Values) if (t.NextDue <= now) return true; return false; } }

        public void Poll()
        {
            long now = Now;
            foreach (var t in Timers.Values.Where(t => t.NextDue <= now).ToList())
            {
                if (!Timers.ContainsKey(t.Id)) continue;
                if (t.Periodic) t.NextDue = Math.Max(t.NextDue + t.Delay, now - t.Delay * 10L); // catch up, but never burst endlessly
                else Timers.Remove(t.Id);
                const uint TIME_CALLBACK_EVENT_SET = 0x10, TIME_CALLBACK_EVENT_PULSE = 0x20;
                if ((t.Flags & (TIME_CALLBACK_EVENT_SET | TIME_CALLBACK_EVENT_PULSE)) != 0)
                {
                    if (E.Handles.Get(t.Callback) is EventObject ev) ev.Signaled = true;
                }
                else E.CallGuest(t.Callback, t.Id, 0, t.User, 0, 0);
            }
            if (Timers.Count == 0) E.Async.Unregister(this);
        }
    }

    public static readonly TimerQueue Timers = new();

    // ------------------------------------------------------------------ PlaySound

    /// <summary>Common implementation of PlaySound and sndPlaySound.</summary>
    public static bool PlaySoundCore(uint psz, uint flags, bool wide)
    {
        if (psz == 0 || (flags & SND_PURGE) != 0) { Audio.StopSound(); return true; }
        bool wait = (flags & SND_ASYNC) == 0, loop = (flags & SND_LOOP) != 0 && !wait;
        bool played = false;

        if ((flags & SND_ALIAS_ID) == SND_ALIAS_ID)
        {
            string alias = (char)(psz >> 8) switch
            {
                '*' => "SystemAsterisk", '?' => "SystemQuestion", 'H' => "SystemHand", '!' => "SystemExclamation",
                'S' => "SystemStart", 'E' => "SystemExit", _ => "SystemDefault",
            };
            played = Audio.PlaySystemSound(alias, wait);
        }
        else if ((flags & SND_RESOURCE) == SND_RESOURCE)
        {
            Trace("PlaySound(SND_RESOURCE): resources are not supported");
        }
        else if ((flags & SND_MEMORY) != 0)
        {
            if (M.Read32(psz) == FOURCC_RIFF)
            {
                uint size = Math.Min(M.Read32(psz + 4) + 8, 256u << 20);
                played = Audio.PlayWave(M.ReadBytes(psz, (int)size), loop, wait);
            }
        }
        else
        {
            string name = wide ? U(psz) : A(psz);
            if ((flags & SND_FILENAME) == 0) played = Audio.PlaySystemSound(name, wait);
            if (!played && (flags & SND_ALIAS) == 0)
            {
                string host = E.Paths.ToHost(name);
                if (!File.Exists(host) && !Path.HasExtension(host)) host = E.Paths.ToHost(name + ".wav");
                if (File.Exists(host)) played = Audio.PlayWave(File.ReadAllBytes(host), loop, wait);
                else Trace($"PlaySound(\"{name}\"): file not found ({host})");
            }
        }
        if (!played && (flags & SND_NODEFAULT) == 0) Audio.PlaySystemSound(".Default", wait);
        return played;
    }

    // ------------------------------------------------------------------ mmio

    /// <summary>An open mmio file (disk file or memory buffer).</summary>
    public sealed class MmioFile
    {
        public required Stream Stream;
        public uint MemoryBuffer;      // guest buffer for MEM files (written back on close)
        public bool Writable;
    }

    public static MmioFile? Mmio(uint h) => E.Handles.Get<MmioFile>(h);

    public static uint MmioOpenCore(string? name, uint info, uint flags, uint nameBuf, bool wide)
    {
        void SetError(uint e) { if (info != 0) M.Write16(info + 12, (ushort)e); }
        string? host = name == null ? null : E.Paths.ToHost(name);
        if ((flags & MMIO_PARSE) != 0)
        {
            string full = E.Paths.ToWin(Path.GetFullPath(E.Paths.ToHost(name ?? ".")));
            if (wide) M.WriteUtf16(nameBuf, full); else E.WriteAnsiString(nameBuf, full);
            return 1;
        }
        if ((flags & MMIO_EXIST) != 0) return host != null && File.Exists(host) ? 1u : 0u;
        if ((flags & MMIO_DELETE) != 0)
        {
            if (host == null || !File.Exists(host)) { SetError(MMIOERR_FILENOTFOUND); return 0; }
            try { File.Delete(host); return 1; } catch { SetError(MMIOERR_CANNOTOPEN); return 0; }
        }
        uint mode = flags & MMIO_RWMODE;
        bool write = mode is MMIO_WRITE or MMIO_READWRITE;
        // Memory file: MMIOINFO.fccIOProc = 'MEM ', pchBuffer/cchBuffer describe the data
        if (info != 0 && M.Read32(info + 4) == FOURCC_MEM && M.Read32(info + 24) != 0)
        {
            uint buf = M.Read32(info + 24), len = M.Read32(info + 20);
            var ms = new MemoryStream();
            ms.Write(M.ReadBytes(buf, (int)len));
            ms.Position = 0;
            return E.Handles.Add(new MmioFile { Stream = ms, MemoryBuffer = buf, Writable = write });
        }
        if (host == null) { SetError(MMIOERR_CANNOTOPEN); return 0; }
        try
        {
            var fm = (flags & MMIO_CREATE) != 0 ? FileMode.Create : FileMode.Open;
            var fa = (flags & MMIO_CREATE) != 0 || mode == MMIO_READWRITE ? FileAccess.ReadWrite : write ? FileAccess.Write : FileAccess.Read;
            var fs = new FileStream(host, fm, fa, FileShare.ReadWrite);
            return E.Handles.Add(new MmioFile { Stream = fs, Writable = write || (flags & MMIO_CREATE) != 0 });
        }
        catch (FileNotFoundException) { SetError(MMIOERR_FILENOTFOUND); return 0; }
        catch (Exception) { SetError(MMIOERR_CANNOTOPEN); return 0; }
    }

    public static uint ReadU32(Stream s)
    {
        Span<byte> b = stackalloc byte[4];
        return s.Read(b) == 4 ? BitConverter.ToUInt32(b) : throw new EndOfStreamException();
    }

    public static void WriteU32(Stream s, uint v) => s.Write(BitConverter.GetBytes(v));

    public static uint StringToFourCC(string s, uint flags)
    {
        s = (s + "    ")[..4];
        if ((flags & MMIO_TOUPPER) != 0) s = s.ToUpperInvariant();
        return FourCC(s);
    }
}
