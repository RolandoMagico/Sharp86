using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LCMapStringA
{
    public static int Call(uint lcid, uint flags, uint src, int len, uint dst, int dstLen)
    {
        string s = len < 0 ? A(src) + "\0" : Emulator.Ansi.GetString(M.ReadBytes(src, len));
        var b = Emulator.Ansi.GetBytes(MapString(flags, s));
        if (dstLen == 0)
            return b.Length;
        if (b.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.Write(dst, b);
        return b.Length;
    }
}
