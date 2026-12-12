using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateSemaphoreExW
{
    public static uint Call(uint sa, int init, int max, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : U(name), () => new SemaphoreObject { Count = init, Max = max });
}
