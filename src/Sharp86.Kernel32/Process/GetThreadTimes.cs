using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetThreadTimes
{
    public static bool Call(uint h, uint create, uint exit, uint kernel, uint user) => GetProcessTimes.Call(h, create, exit, kernel, user);
}
