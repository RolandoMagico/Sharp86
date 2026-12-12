using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("ctime"), Export("_ctime32")]
public static class ctime
{
    public static uint Call(uint pt)
    {
        uint tm = localtime.Call(pt);
        return tm == 0 ? 0 : asctime.Call(tm);
    }
}
