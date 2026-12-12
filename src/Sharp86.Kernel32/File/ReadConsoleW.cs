using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReadConsoleW
{
    public static bool Call(uint h, uint buf, uint n, uint pRead, uint ctl)
    {
        var tmp = new byte[n];
        int got = E.Console.Read(tmp);
        string s = ConsoleIO.Enc(E.Console.InputCodePage).GetString(tmp, 0, got);
        M.WriteUtf16(buf, s, false);
        if (pRead != 0)
            M.Write32(pRead, (uint)s.Length);
        return true;
    }
}
