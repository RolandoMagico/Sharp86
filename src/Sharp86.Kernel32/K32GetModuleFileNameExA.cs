using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
[Export("K32GetModuleFileNameExA")]
public static class K32GetModuleFileNameExA
{
    public static uint Call(uint proc, uint mod, uint buf, uint size) => GetModuleFileNameA.Call(mod, buf, size);
}
