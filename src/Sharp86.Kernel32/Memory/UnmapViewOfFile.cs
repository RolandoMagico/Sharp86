using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Unmaps a view; changes of a writable view are written back to the file.</summary>
[Dll("kernel32.dll")]
public static class UnmapViewOfFile
{
    public static bool Call(uint address) => UnmapViewCore(address);
}
