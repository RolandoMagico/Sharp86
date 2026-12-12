using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetModuleHandleExA
{
    public static bool Call(uint flags, uint name, uint ph) => ModuleHandleEx(flags, name, ph, false);
}
