using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class rand_s
{
    public static int Call(uint p)
    {
        M.Write32(p, (uint)Random.Shared.NextInt64(0, 0x100000000));
        return 0;
    }
}
