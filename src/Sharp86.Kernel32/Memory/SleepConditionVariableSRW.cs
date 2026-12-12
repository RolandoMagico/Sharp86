using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SleepConditionVariableSRW
{
    public static bool Call(uint cv, uint l, uint ms, uint flags)
    {
        Sleep.Call(Math.Min(ms, 10));
        return FailB(1460);
    }
}
