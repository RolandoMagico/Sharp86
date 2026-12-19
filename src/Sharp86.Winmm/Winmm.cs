using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>winmm.dll (timers, waveOut, PlaySound, mmio; MIDI/MCI/joystick stubs): constants, callbacks and error texts.</summary>
[Dll("winmm.dll")]
public static partial class Winmm
{
    // MMRESULT values
    public const uint MMSYSERR_NOERROR = 0;
    public const uint MMSYSERR_ERROR = 1;
    public const uint MMSYSERR_BADDEVICEID = 2;
    public const uint MMSYSERR_INVALHANDLE = 5;
    public const uint MMSYSERR_NODRIVER = 6;
    public const uint MMSYSERR_NOMEM = 7;
    public const uint MMSYSERR_NOTSUPPORTED = 8;
    public const uint MMSYSERR_INVALFLAG = 10;
    public const uint MMSYSERR_INVALPARAM = 11;
    public const uint WAVERR_BADFORMAT = 32;
    public const uint WAVERR_STILLPLAYING = 33;
    public const uint WAVERR_UNPREPARED = 34;
    public const uint TIMERR_NOCANDO = 97;
    public const uint JOYERR_PARMS = 165;
    public const uint JOYERR_NOCANDO = 166;
    public const uint JOYERR_UNPLUGGED = 167;
    public const uint MCIERR_DEVICE_NOT_INSTALLED = 306;
    public const uint MMIOERR_FILENOTFOUND = 257;
    public const uint MMIOERR_CANNOTOPEN = 259;
    public const uint MMIOERR_CANNOTREAD = 261;
    public const uint MMIOERR_CANNOTWRITE = 262;
    public const uint MMIOERR_CANNOTSEEK = 263;
    public const uint MMIOERR_CANNOTEXPAND = 264;
    public const uint MMIOERR_CHUNKNOTFOUND = 265;
    public const uint MMIOERR_UNBUFFERED = 266;

    // waveOut
    public const uint WAVE_MAPPER = 0xFFFFFFFF;
    public const uint WAVE_FORMAT_QUERY = 1;
    public const uint CALLBACK_TYPEMASK = 0x70000;
    public const uint CALLBACK_NULL = 0;
    public const uint CALLBACK_WINDOW = 0x10000;
    public const uint CALLBACK_THREAD = 0x20000;
    public const uint CALLBACK_FUNCTION = 0x30000;
    public const uint CALLBACK_EVENT = 0x50000;
    public const uint WOM_OPEN = 0x3BB;
    public const uint WOM_CLOSE = 0x3BC;
    public const uint WOM_DONE = 0x3BD;
    public const uint WHDR_DONE = 1;
    public const uint WHDR_PREPARED = 2;
    public const uint WHDR_BEGINLOOP = 4;
    public const uint WHDR_ENDLOOP = 8;
    public const uint WHDR_INQUEUE = 0x10;
    public const uint TIME_MS = 1;
    public const uint TIME_SAMPLES = 2;
    public const uint TIME_BYTES = 4;

    // PlaySound
    public const uint SND_ASYNC = 0x1;
    public const uint SND_NODEFAULT = 0x2;
    public const uint SND_MEMORY = 0x4;
    public const uint SND_LOOP = 0x8;
    public const uint SND_NOSTOP = 0x10;
    public const uint SND_PURGE = 0x40;
    public const uint SND_ALIAS = 0x10000;
    public const uint SND_FILENAME = 0x20000;
    public const uint SND_RESOURCE = 0x40004;
    public const uint SND_ALIAS_ID = 0x110000;

    // mmio
    public const uint MMIO_RWMODE = 3;
    public const uint MMIO_WRITE = 1;
    public const uint MMIO_READWRITE = 2;
    public const uint MMIO_CREATE = 0x1000;
    public const uint MMIO_PARSE = 0x100;
    public const uint MMIO_DELETE = 0x200;
    public const uint MMIO_EXIST = 0x4000;
    public const uint MMIO_FINDCHUNK = 0x10;
    public const uint MMIO_FINDRIFF = 0x20;
    public const uint MMIO_FINDLIST = 0x40;
    public const uint MMIO_CREATERIFF = 0x20;
    public const uint MMIO_CREATELIST = 0x40;
    public const uint MMIO_DIRTY = 0x10000000;
    public const uint MMIO_TOUPPER = 0x10;
    public static readonly uint FOURCC_RIFF = FourCC("RIFF");
    public static readonly uint FOURCC_LIST = FourCC("LIST");
    public static readonly uint FOURCC_MEM = FourCC("MEM ");

    public static uint FourCC(string s) => (uint)(s[0] | (s[1] << 8) | (s[2] << 16) | (s[3] << 24));

    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[winmm] " + message);
        }
    }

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

    /// <summary>Reads a WAVEFORMATEX; null if the format is not PCM/float.</summary>
    public static AudioFormat? ReadFormat(uint p)
    {
        if (p == 0)
        {
            return null;
        }

        ushort tag = M.Read16(p);
        int channels = M.Read16(p + 2), rate = (int)M.Read32(p + 4), bits = M.Read16(p + 14);
        bool isFloat = tag == 3;
        if (tag == 0xFFFE && M.Read16(p + 16) >= 22)
        {
            // WAVE_FORMAT_EXTENSIBLE: first DWORD of the sub-format GUID
            uint sub = M.Read32(p + 24);
            if (sub == 3)
            {
                isFloat = true;
            }
            else if (sub != 1)
            {
                return null;
            }
        }
        else if (tag != 1 && tag != 3)
        {
            return null;
        }

        if (channels is < 1 or > 8 || rate is < 1000 or > 384000)
        {
            return null;
        }

        if (isFloat ? bits != 32 : bits is not (8 or 16 or 24 or 32))
        {
            return null;
        }

        return new AudioFormat(rate, channels, bits, isFloat);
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
        if (buf == 0 || size == 0)
        {
            return MMSYSERR_INVALPARAM;
        }

        string t = ErrorText(code);
        if (t.Length >= size)
        {
            t = t[..((int)size - 1)];
        }

        if (wide)
        {
            M.WriteUtf16(buf, t);
        }
        else
        {
            E.WriteAnsiString(buf, t);
        }

        return MMSYSERR_NOERROR;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Returns the version of the multimedia system (3.10).</summary>
    [Export]
    public static uint mmsystemGetVersion() => 0x030A;
}
