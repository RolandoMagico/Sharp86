using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class RtlUnwind
{
    public static void Call(ApiCall c, uint targetFrame, uint targetIp, uint excRecord, uint returnValue)
    {
        E.Unwind(targetFrame, excRecord);
        CPU.R[X86Cpu.EAX] = returnValue;
    }
}
