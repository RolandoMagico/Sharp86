using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Creates a file mapping (of a file, or shared memory for INVALID_HANDLE_VALUE).</summary>
[Dll("kernel32.dll")]
public static class CreateFileMappingA
{
    public static uint Call(uint hFile, uint sa, uint protect, uint sizeHigh, uint sizeLow, uint name) => CreateFileMappingCore(hFile, protect, sizeHigh, sizeLow, name == 0 ? null : false ? U(name) : A(name));
}
