using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Maps a view of a file mapping (the requested base address is not honoured).</summary>
[Dll("kernel32.dll")]
public static class MapViewOfFileEx
{
    public static uint Call(uint hMapping, uint access, uint offsetHigh, uint offsetLow, uint size, uint baseAddress) => MapViewCore(hMapping, access, offsetLow, size);
}
