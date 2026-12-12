using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateEventExW
{
    public static uint Call(uint sa, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : U(name), () => new EventObject { ManualReset = (flags & 1) != 0, Signaled = (flags & 2) != 0 });
}
