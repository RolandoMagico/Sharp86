using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class lstrcpynA
{
    public static uint Call(uint d, uint s, int n)
    {
        if (n <= 0)
            return d;
        int len = Math.Min(M.StrLen(s), n - 1);
        M.Write(d, M.ReadBytes(s, len));
        M.Write8(d + (uint)len, 0);
        return d;
    }
}
