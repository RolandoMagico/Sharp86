using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Opens a named file mapping.</summary>
[Dll("kernel32.dll")]
public static class OpenFileMappingA
{
    public static uint Call(uint access, bool inherit, uint name) => OpenFileMappingCore(false ? U(name) : A(name));
}
