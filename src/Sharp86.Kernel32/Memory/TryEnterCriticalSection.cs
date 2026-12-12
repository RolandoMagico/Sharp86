using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class TryEnterCriticalSection
{
    public static bool Call(uint cs)
    {
        EnterCriticalSection.Call(cs);
        return true;
    }
}
