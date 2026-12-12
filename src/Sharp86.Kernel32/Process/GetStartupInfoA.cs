using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetStartupInfoA
{
    public static void Call(uint p)
    {
        M.Fill(p, 0, 68);
        M.Write32(p, 68);
    }
}
