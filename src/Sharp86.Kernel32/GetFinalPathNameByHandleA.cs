using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFinalPathNameByHandleA
{
    public static uint Call(uint h, uint buf, uint size, uint flags) => FinalPath(h, buf, size, false);
}
