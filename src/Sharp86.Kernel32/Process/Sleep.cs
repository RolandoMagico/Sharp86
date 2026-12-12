using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class Sleep
{
    public static void Call(uint ms)
    {
        // Delivers multimedia timer and audio callbacks while sleeping
        E.Async.Sleep(ms);
    }
}
