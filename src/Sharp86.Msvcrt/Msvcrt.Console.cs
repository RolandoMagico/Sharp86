using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: console input and output.</summary>
public static partial class Msvcrt
{
    [Export]
    public static uint _cgets(uint buf)
    {
        int max = M.Read8(buf);
        fgets(buf + 2, max, Iob);
        int n = M.StrLen(buf + 2);
        M.Write8(buf + 1, (byte)n);
        return buf + 2;
    }

    [Export]
    public static int _cprintf(ApiCall c, uint fmt) => printf(c, fmt);

    [Export]
    public static int _cputs(uint s) => fputs(s, StdoutFile);

    [Export]
    public static int _getch()
    {
        E.Console.Flush();
        if (!Console.IsInputRedirected)
        {
            var k = Console.ReadKey(true);
            return k.KeyChar == '\n' ? '\r' : k.KeyChar;
        }

        int c = FileGetc(Iob);
        return c == '\n' ? '\r' : c;
    }

    [Export]
    public static int _getche()
    {
        int c = _getch();
        if (c > 0)
        {
            putchar(c);
        }

        return c;
    }

    [Export]
    public static int _getwch() => _getch();

    [Export]
    public static int _kbhit()
    {
        try
        {
            return !Console.IsInputRedirected && Console.KeyAvailable ? 1 : 0;
        }
        catch
        {
            return 0;
        }
    }

    [Export]
    public static int _putch(int c) => putchar(c);

    [Export]
    public static uint _putwch(uint c) => fputwc(c, StdoutFile);
}
