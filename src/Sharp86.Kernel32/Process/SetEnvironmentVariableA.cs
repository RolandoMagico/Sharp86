using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetEnvironmentVariableA
{
    public static bool Call(uint name, uint value)
    {
        if (value == 0)
            E.Environment.Remove(A(name));
        else
            E.Environment[A(name)] = A(value);
        return true;
    }
}
