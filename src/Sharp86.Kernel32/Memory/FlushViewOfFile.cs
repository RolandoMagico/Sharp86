using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Writes the changes of a mapped view back to the file.</summary>
[Dll("kernel32.dll")]
public static class FlushViewOfFile
{
    public static bool Call(uint address, uint size)
    {
        var m = MappingAt(address);
        if (m == null) return FailB(487);
        FlushMapping(m);
        return true;
    }
}
