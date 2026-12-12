using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wsetlocale
{
    public static uint Call(int cat, uint locale)
    {
        uint b = StaticBuf("wlocale", 64);
        M.WriteUtf16(b, "C");
        return b;
    }
}
