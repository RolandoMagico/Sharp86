using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateMutexW
{
    public static uint Call(uint sa, bool owner, uint name) => NamedObject(name == 0 ? null : U(name), () => new MutexObject { Count = owner ? 1 : 0 });
}
