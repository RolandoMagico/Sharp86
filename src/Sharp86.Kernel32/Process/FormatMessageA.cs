using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FormatMessageA
{
    public static uint Call(uint flags, uint source, uint msgId, uint lang, uint buf, uint size, uint args) => FormatMsg(flags, source, msgId, buf, size, false);
}
