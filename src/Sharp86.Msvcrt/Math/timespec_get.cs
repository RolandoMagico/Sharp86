using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class timespec_get
{
    public static int Call(uint p, int b)
    {
        var n = DateTimeOffset.UtcNow;
        M.Write64(p, (ulong)n.ToUnixTimeSeconds());
        M.Write32(p + 8, (uint)(n.Millisecond * 1000000));
        return b;
    }
}
