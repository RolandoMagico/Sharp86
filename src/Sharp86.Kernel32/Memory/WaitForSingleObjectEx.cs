using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WaitForSingleObjectEx
{
    public static uint Call(uint h, uint ms, bool alertable) => WaitForSingleObject.Call(h, ms);
}
