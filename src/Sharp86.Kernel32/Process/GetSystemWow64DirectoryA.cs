using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetSystemWow64DirectoryA
{
    public static uint Call(uint buf, uint size) => OutA(@"C:\windows\syswow64", buf, size);
}
