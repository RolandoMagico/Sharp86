using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class VirtualQueryEx
{
    public static uint Call(uint h, uint addr, uint mbi, uint len) => VirtualQuery.Call(addr, mbi, len);
}
