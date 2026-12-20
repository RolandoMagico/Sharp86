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
    public static (uint Ptr, int Len) LoadStringPointer(uint hInst, uint id)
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

    /// <summary>CharLowerA, CharLowerW: converts a character or a string to lower case.</summary>
    [ExportAnsiAndWide]
    public static uint CharLower(uint p, bool wide)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToLowerInvariant((char)p);
        }

        WriteString(p, Utf16OrAnsi(p, wide).ToLowerInvariant(), wide);
        return p;
    }

    [Export]
    public static uint CharLowerBuffA(uint p, uint n)
    {
        var s = Emulator.Ansi.GetString(M.ReadBytes(p, (int)n)).ToLowerInvariant();
        M.Write(p, Emulator.Ansi.GetBytes(s));
        return n;
    }

    /// <summary>CharNextA, CharNextW: returns a pointer to the next character.</summary>
    [ExportAnsiAndWide]
    public static uint CharNext(uint p, bool wide) => (wide ? M.Read16(p) : M.Read8(p)) == 0 ? p : p + CharSize(wide);

    /// <summary>CharPrevA, CharPrevW: returns a pointer to the previous character.</summary>
    [ExportAnsiAndWide]
    public static uint CharPrev(uint start, uint p, bool wide) => p > start ? p - CharSize(wide) : start;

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

    /// <summary>CharUpperA, CharUpperW: converts a character or a string to upper case.</summary>
    [ExportAnsiAndWide]
    public static uint CharUpper(uint p, bool wide)
    {
        if (p < 0x10000)
        {
            return (uint)char.ToUpperInvariant((char)p);
        }

        WriteString(p, Utf16OrAnsi(p, wide).ToUpperInvariant(), wide);
        return p;
    }

    [Export]
    public static uint CharUpperBuffA(uint p, uint n)
    {
        var s = Emulator.Ansi.GetString(M.ReadBytes(p, (int)n)).ToUpperInvariant();
        M.Write(p, Emulator.Ansi.GetBytes(s));
        return n;
    }

    /// <summary>IsCharAlphaA, IsCharAlphaW: checks whether a character is a letter.</summary>
    [ExportAnsiAndWide]
    public static bool IsCharAlpha(uint c, bool wide) => char.IsLetter(wide ? (char)c : Emulator.Ansi.GetString([(byte)c])[0]);

    /// <summary>IsCharAlphaNumericA, IsCharAlphaNumericW: checks whether a character is a letter or a digit.</summary>
    [ExportAnsiAndWide]
    public static bool IsCharAlphaNumeric(uint c, bool wide) => char.IsLetterOrDigit(wide ? (char)c : Emulator.Ansi.GetString([(byte)c])[0]);

    [Export]
    public static bool IsCharLowerA(uint c) => char.IsLower(Emulator.Ansi.GetString([(byte)c])[0]);

    [Export]
    public static bool IsCharUpperA(uint c) => char.IsUpper(Emulator.Ansi.GetString([(byte)c])[0]);

    /// <summary>LoadStringA, LoadStringW: loads a string resource. LoadStringW with cchBufferMax 0 returns a pointer into the resource.</summary>
    [ExportAnsiAndWide]
    public static int LoadString(uint hInstance, uint id, uint buf, int max, bool wide)
    {
        if (wide && max == 0)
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
        if (buf == 0 || max <= 0)
        {
            return 0;
        }

        if (s == null)
        {
            WriteString(buf, string.Empty, wide);
            return 0;
        }

        return WriteText(buf, s, (uint)max, wide);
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

    /// <summary>wsprintfA, wsprintfW: formats a text with variable arguments.</summary>
    [ExportAnsiAndWide]
    [Cdecl]
    public static int wsprintf(ApiCall c, uint buf, uint fmt, bool wide) => WsOut(buf, CFormat.Printf(M, wide ? U(fmt) : M.ReadAnsi(fmt), c.Args(2), wide), wide);

    /// <summary>wvsprintfA, wvsprintfW: formats a text with an argument list.</summary>
    [ExportAnsiAndWide]
    public static int wvsprintf(uint buf, uint fmt, uint va, bool wide) => WsOut(buf, CFormat.Printf(M, wide ? U(fmt) : M.ReadAnsi(fmt), new VaList(M, va), wide), wide);
}
