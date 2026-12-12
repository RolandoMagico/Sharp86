using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("time"), Export("_time32")]
public static class time
{
    public static int Call(uint p)
    {
        int t = (int)Now();
        if (p != 0)
            M.Write32(p, (uint)t);
        return t;
    }
}
