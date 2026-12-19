using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: characters, string resources and wsprintf.</content>
public static partial class User32
{
    /// <summary>LoadString: strings are stored in blocks of 16 (RT_STRING, name = id / 16 + 1).</summary>
    public static string? LoadStringCore(uint hInst, uint id)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_STRING), ResId.FromId((ushort)((id >> 4) + 1)));
        if (data == 0)
        {
            return null;
        }

        uint p = data;
        for (uint i = 0; i < 16 && p < data + size; i++)
        {
            ushort len = M.Read16(p);
            if (i == (id & 15))
            {
                return len == 0 ? null : M.ReadUtf16(p + 2, len);
            }

            p += 2 + ((uint)len * 2);
        }

        return null;
    }

    /// <summary>Address of the counted string in the resource (for LoadStringW with cchBufferMax 0).</summary>
    public static (uint ptr, int len) LoadStringPointer(uint hInst, uint id)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_STRING), ResId.FromId((ushort)((id >> 4) + 1)));
        if (data == 0)
        {
            return (0, 0);
        }

        uint p = data;
        for (uint i = 0; i < 16 && p < data + size; i++)
        {
            ushort len = M.Read16(p);
            if (i == (id & 15))
            {
                return (p + 2, len);
            }

            p += 2 + ((uint)len * 2);
        }

        return (0, 0);
    }

    public static int WsOut(uint buf, string s, bool wide)
    {
        if (s.Length > 1023)
        {
            s = s[..1023];
        }

        if (wide)
        {
            M.WriteUtf16(buf, s);
        }
        else
        {
            M.Write(buf, Latin1.GetBytes(s));
            M.Write8(buf + (uint)s.Length, 0);
        }

        return s.Length;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CharLowerA(uint p)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToLowerInvariant((char)p);
        }

        E.WriteAnsiString(p, A(p).ToLowerInvariant());
        return p;
    }

    [Export]
    public static uint CharLowerBuffA(uint p, uint n)
    {
        var s = Emulator.Ansi.GetString(M.ReadBytes(p, (int)n)).ToLowerInvariant();
        M.Write(p, Emulator.Ansi.GetBytes(s));
        return n;
    }

    [Export]
    public static uint CharLowerW(uint p)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToLowerInvariant((char)p);
        }

        M.WriteUtf16(p, U(p).ToLowerInvariant());
        return p;
    }

    [Export]
    public static uint CharNextA(uint p) => M.Read8(p) == 0 ? p : p + 1;

    [Export]
    public static uint CharNextW(uint p) => M.Read16(p) == 0 ? p : p + 2;

    [Export]
    public static uint CharPrevA(uint start, uint p) => p > start ? p - 1 : start;

    [Export]
    public static uint CharPrevW(uint start, uint p) => p > start ? p - 2 : start;

    [Export]
    public static bool CharToOemA(uint src, uint dst)
    {
        M.Write(dst, ConsoleIO.Enc(437).GetBytes(A(src)));
        M.Write8(dst + (uint)M.StrLen(src), 0);
        return true;
    }

    [Export]
    public static bool CharToOemBuffA(uint src, uint dst, uint n)
    {
        M.Write(dst, ConsoleIO.Enc(437).GetBytes(Emulator.Ansi.GetString(M.ReadBytes(src, (int)n))));
        return true;
    }

    [Export]
    public static uint CharUpperA(uint p)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToUpperInvariant((char)p);
        }

        E.WriteAnsiString(p, A(p).ToUpperInvariant());
        return p;
    }

    [Export]
    public static uint CharUpperBuffA(uint p, uint n)
    {
        var s = Emulator.Ansi.GetString(M.ReadBytes(p, (int)n)).ToUpperInvariant();
        M.Write(p, Emulator.Ansi.GetBytes(s));
        return n;
    }

    [Export]
    public static uint CharUpperW(uint p)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToUpperInvariant((char)p);
        }

        M.WriteUtf16(p, U(p).ToUpperInvariant());
        return p;
    }

    [Export]
    public static bool IsCharAlphaA(uint c) => char.IsLetter(Emulator.Ansi.GetString([(byte)c])[0]);

    [Export]
    public static bool IsCharAlphaNumericA(uint c) => char.IsLetterOrDigit(Emulator.Ansi.GetString([(byte)c])[0]);

    [Export]
    public static bool IsCharAlphaNumericW(uint c) => char.IsLetterOrDigit((char)c);

    [Export]
    public static bool IsCharAlphaW(uint c) => char.IsLetter((char)c);

    [Export]
    public static bool IsCharLowerA(uint c) => char.IsLower(Emulator.Ansi.GetString([(byte)c])[0]);

    [Export]
    public static bool IsCharUpperA(uint c) => char.IsUpper(Emulator.Ansi.GetString([(byte)c])[0]);

    /// <summary>Loads a string resource (ANSI).</summary>
    [Export]
    public static int LoadStringA(uint hInstance, uint id, uint buf, int max)
    {
        string? s = LoadStringCore(hInstance, id);
        if (buf == 0 || max <= 0)
        {
            return 0;
        }

        if (s == null)
        {
            M.Write8(buf, 0);
            return 0;
        }

        return WriteText(buf, s, (uint)max, false);
    }

    /// <summary>Loads a string resource (UTF-16; with cchBufferMax 0 it returns a pointer into the resource).</summary>
    [Export]
    public static int LoadStringW(uint hInstance, uint id, uint buf, int max)
    {
        if (max == 0)
        {
            // returns a read-only pointer to the string inside the resource
            var (p, len) = LoadStringPointer(hInstance, id);
            if (buf != 0)
            {
                M.Write32(buf, p);
            }

            return len;
        }

        string? s = LoadStringCore(hInstance, id);
        if (buf == 0 || max < 0)
        {
            return 0;
        }

        if (s == null)
        {
            M.Write16(buf, 0);
            return 0;
        }

        return WriteText(buf, s, (uint)max, true);
    }

    [Export]
    public static bool OemToCharA(uint src, uint dst)
    {
        E.WriteAnsiString(dst, ConsoleIO.Enc(437).GetString(M.ReadBytes(src, M.StrLen(src))));
        return true;
    }

    [Export]
    public static bool OemToCharBuffA(uint src, uint dst, uint n)
    {
        M.Write(dst, Emulator.Ansi.GetBytes(ConsoleIO.Enc(437).GetString(M.ReadBytes(src, (int)n))));
        return true;
    }

    [Export]
    [Cdecl]
    public static int wsprintfA(ApiCall c, uint buf, uint fmt) => WsOut(buf, CFormat.Printf(M, M.ReadAnsi(fmt), c.Args(2), false), false);

    [Export]
    [Cdecl]
    public static int wsprintfW(ApiCall c, uint buf, uint fmt) => WsOut(buf, CFormat.Printf(M, U(fmt), c.Args(2), true), true);

    [Export]
    public static int wvsprintfA(uint buf, uint fmt, uint va) => WsOut(buf, CFormat.Printf(M, M.ReadAnsi(fmt), new VaList(M, va), false), false);

    [Export]
    public static int wvsprintfW(uint buf, uint fmt, uint va) => WsOut(buf, CFormat.Printf(M, U(fmt), new VaList(M, va), true), true);
}
