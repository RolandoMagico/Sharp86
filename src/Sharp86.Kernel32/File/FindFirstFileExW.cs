using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FindFirstFileExW
{
    public static uint Call(uint pattern, uint level, uint data, uint op, uint filter, uint flags) => FindFirst(U(pattern), data, true);
}
