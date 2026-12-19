using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: the console.</summary>
public static partial class Kernel32
{
    [Export]
    public static bool AllocConsole() => true;

    [Export]
    public static bool AttachConsole(uint pid) => true;

    [Export]
    public static bool FillConsoleOutputAttribute(uint h, uint attr, uint len, uint coord, uint pWritten)
    {
        if (pWritten != 0)
        {
            M.Write32(pWritten, len);
        }

        return true;
    }

    [Export]
    public static bool FillConsoleOutputCharacterA(uint h, uint ch, uint len, uint coord, uint pWritten)
    {
        if (coord == 0 && len >= 80 * 20 && (byte)ch == ' ' && !Console.IsOutputRedirected)
        {
            E.Console.WriteText(false, "\u001b[2J\u001b[H");
        }

        if (pWritten != 0)
        {
            M.Write32(pWritten, len);
        }

        return true;
    }

    [Export]
    public static bool FillConsoleOutputCharacterW(uint h, uint ch, uint len, uint coord, uint pWritten) => FillConsoleOutputCharacterA(h, ch, len, coord, pWritten);

    [Export]
    public static bool FlushConsoleInputBuffer(uint h) => true;

    [Export]
    public static bool FreeConsole() => true;

    [Export]
    public static bool GenerateConsoleCtrlEvent(uint ev, uint group) => true;

    [Export]
    public static uint GetConsoleCP() => E.Console.InputCodePage;

    [Export]
    public static bool GetConsoleCursorInfo(uint h, uint p)
    {
        M.Write32(p, 25);
        M.Write32(p + 4, 1);
        return true;
    }

    [Export]
    public static bool GetConsoleMode(uint h, uint p)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f?.Console == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.Write32(p, f.Console == ConsoleKind.In ? 0x1F7u : 0x7u);
        return true;
    }

    [Export]
    public static uint GetConsoleOutputCP() => E.Console.OutputCodePage;

    [Export]
    public static bool GetConsoleScreenBufferInfo(uint h, uint p)
    {
        int w = 80, hgt = 25;
        try
        {
            if (!Console.IsOutputRedirected)
            {
                w = Console.WindowWidth;
                hgt = Console.WindowHeight;
            }
        }
        catch
        {
        }

        M.Write16(p, (ushort)w);
        M.Write16(p + 2, 9999);
        M.Write16(p + 4, 0);
        M.Write16(p + 6, 0);
        M.Write16(p + 8, E.Console.Attributes);
        M.Write16(p + 10, 0);
        M.Write16(p + 12, 0);
        M.Write16(p + 14, (ushort)(w - 1));
        M.Write16(p + 16, (ushort)(hgt - 1));
        M.Write16(p + 18, (ushort)w);
        M.Write16(p + 20, (ushort)hgt);
        return true;
    }

    [Export]
    public static bool GetConsoleScreenBufferInfoEx(uint h, uint p)
    {
        M.Fill(p + 4, 0, M.Read32(p) - 4);
        return GetConsoleScreenBufferInfo(h, p + 4);
    }

    [Export]
    public static uint GetConsoleTitleA(uint buf, uint size) => OutA("sharp86", buf, size);

    [Export]
    public static uint GetConsoleTitleW(uint buf, uint size) => OutW("sharp86", buf, size);

    [Export]
    public static uint GetConsoleWindow() => 0;

    [Export]
    public static uint GetLargestConsoleWindowSize(uint h) => (50u << 16) | 132;

    [Export]
    public static bool GetNumberOfConsoleInputEvents(uint h, uint p)
    {
        M.Write32(p, 0);
        return true;
    }

    [Export]
    public static bool PeekConsoleInputA(uint h, uint buf, uint n, uint pRead)
    {
        M.Write32(pRead, 0);
        return true;
    }

    [Export]
    public static bool PeekConsoleInputW(uint h, uint buf, uint n, uint pRead)
    {
        M.Write32(pRead, 0);
        return true;
    }

    [Export]
    public static bool ReadConsoleA(uint h, uint buf, uint n, uint pRead, uint ctl)
    {
        var tmp = new byte[n];
        int got = E.Console.Read(tmp);
        M.Write(buf, tmp.AsSpan(0, got));
        if (pRead != 0)
        {
            M.Write32(pRead, (uint)got);
        }

        return true;
    }

    [Export]
    public static bool ReadConsoleInputA(uint h, uint buf, uint n, uint pRead)
    {
        M.Write32(pRead, 0);
        return true;
    }

    [Export]
    public static bool ReadConsoleInputW(uint h, uint buf, uint n, uint pRead)
    {
        M.Write32(pRead, 0);
        return true;
    }

    [Export]
    public static bool ReadConsoleW(uint h, uint buf, uint n, uint pRead, uint ctl)
    {
        var tmp = new byte[n];
        int got = E.Console.Read(tmp);
        string s = ConsoleIO.Enc(E.Console.InputCodePage).GetString(tmp, 0, got);
        M.WriteUtf16(buf, s, false);
        if (pRead != 0)
        {
            M.Write32(pRead, (uint)s.Length);
        }

        return true;
    }

    [Export]
    public static bool SetConsoleCP(uint cp)
    {
        E.Console.InputCodePage = cp;
        return true;
    }

    [Export]
    public static bool SetConsoleCtrlHandler(uint fn, bool add) => true;

    [Export]
    public static bool SetConsoleCursorInfo(uint h, uint p) => true;

    [Export]
    public static bool SetConsoleCursorPosition(uint h, uint coord)
    {
        int x = (short)(coord & 0xFFFF), y = (short)(coord >> 16);
        if (!Console.IsOutputRedirected)
        {
            E.Console.WriteText(false, $"\u001b[{y + 1};{x + 1}H");
        }

        return true;
    }

    [Export]
    public static bool SetConsoleMode(uint h, uint mode) => E.Handles.Get<FileObject>(h)?.Console != null || FailB(ERROR_INVALID_HANDLE);

    [Export]
    public static bool SetConsoleOutputCP(uint cp)
    {
        E.Console.OutputCodePage = cp;
        return true;
    }

    [Export]
    public static bool SetConsoleScreenBufferInfoEx(uint h, uint p) => true;

    [Export]
    public static bool SetConsoleScreenBufferSize(uint h, uint size) => true;

    [Export]
    public static bool SetConsoleTextAttribute(uint h, uint attr)
    {
        E.Console.SetAttributes((ushort)attr);
        return true;
    }

    [Export]
    public static bool SetConsoleTitleA(uint p)
    {
        if (!Console.IsOutputRedirected)
        {
            E.Console.WriteText(false, $"\u001b]0;{A(p)}\u0007");
        }

        return true;
    }

    [Export]
    public static bool SetConsoleTitleW(uint p)
    {
        if (!Console.IsOutputRedirected)
        {
            E.Console.WriteText(false, $"\u001b]0;{U(p)}\u0007");
        }

        return true;
    }

    [Export]
    public static bool SetConsoleWindowInfo(uint h, bool abs, uint rect) => true;

    [Export]
    public static bool WriteConsoleA(uint h, uint buf, uint n, uint pWritten, uint res)
    {
        var f = E.Handles.Get<FileObject>(h);
        E.Console.Write(f?.Console == ConsoleKind.Err, M.ReadBytes(buf, (int)n));
        if (pWritten != 0)
        {
            M.Write32(pWritten, n);
        }

        return true;
    }

    [Export]
    public static bool WriteConsoleOutputCharacterA(uint h, uint s, uint n, uint coord, uint pW)
    {
        if (pW != 0)
        {
            M.Write32(pW, n);
        }

        return true;
    }

    [Export]
    public static bool WriteConsoleOutputCharacterW(uint h, uint s, uint n, uint coord, uint pW)
    {
        if (pW != 0)
        {
            M.Write32(pW, n);
        }

        return true;
    }

    [Export]
    public static bool WriteConsoleW(uint h, uint buf, uint n, uint pWritten, uint res)
    {
        var f = E.Handles.Get<FileObject>(h);
        E.Console.WriteText(f?.Console == ConsoleKind.Err, M.ReadUtf16(buf, (int)n));
        if (pWritten != 0)
        {
            M.Write32(pWritten, n);
        }

        return true;
    }
}
