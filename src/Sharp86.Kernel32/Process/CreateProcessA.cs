using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateProcessA
{
    public static bool Call(uint app, uint cmd, uint pa, uint ta, bool inherit, uint flags, uint env, uint dir, uint si, uint pi)
    {
        E.Log($"sharp86: CreateProcess(\"{A(app)}\", \"{A(cmd)}\") is not supported.");
        return FailB(ERROR_NOT_SUPPORTED);
    }
}
