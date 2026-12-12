using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
[Export("K32GetModuleFileNameExW")]
public static class K32GetModuleFileNameExW
{
    public static uint Call(uint proc, uint mod, uint buf, uint size) => GetModuleFileNameW.Call(mod, buf, size);
}
