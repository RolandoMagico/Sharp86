using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class OpenProcess
{
    public static uint Call(uint access, bool inherit, uint pid) => pid == E.ProcessId ? 0xFFFFFFFF : Fail(ERROR_INVALID_PARAMETER);
}
