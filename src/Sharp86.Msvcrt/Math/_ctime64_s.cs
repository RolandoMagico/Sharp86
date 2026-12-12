using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ctime64_s
{
    public static int Call(uint buf, uint size, uint pt)
    {
        OutA(AscTime(DateTimeOffset.FromUnixTimeSeconds((long)M.Read64(pt)).LocalDateTime), buf, size);
        return 0;
    }
}
