using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetEnvironmentVariableA
{
    public static uint Call(uint name, uint buf, uint size) => E.Environment.TryGetValue(A(name), out var v) ? OutA(v, buf, size) : Fail(ERROR_ENVVAR_NOT_FOUND);
}
