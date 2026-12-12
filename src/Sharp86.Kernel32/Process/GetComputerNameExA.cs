using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetComputerNameExA
{
    public static bool Call(uint type, uint buf, uint pSize) => NameOut(Environment.MachineName.ToUpperInvariant(), buf, pSize, false);
}
