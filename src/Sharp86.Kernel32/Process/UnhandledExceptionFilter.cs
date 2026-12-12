using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class UnhandledExceptionFilter
{
    public static int Call(uint pointers)
    {
        uint rec = M.Read32(pointers);
        E.Log($"sharp86: UnhandledExceptionFilter – exception 0x{M.Read32(rec):X8} at 0x{M.Read32(rec + 12):X8}");
        return 1; // EXCEPTION_EXECUTE_HANDLER
    }
}
