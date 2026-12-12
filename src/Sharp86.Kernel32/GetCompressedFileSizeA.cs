using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCompressedFileSizeA
{
    public static uint Call(uint p, uint high)
    {
        var fi = new FileInfo(E.Paths.ToHost(A(p)));
        if (high != 0)
            M.Write32(high, 0);
        return fi.Exists ? (uint)fi.Length : 0xFFFFFFFF;
    }
}
