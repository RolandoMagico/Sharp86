using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCurrentDirectoryA
{
    public static uint Call(uint size, uint buf) => OutA(E.Paths.ToWin(Directory.GetCurrentDirectory()), buf, size);
}
