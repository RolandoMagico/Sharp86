using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Replaces a BSTR by a string of a given length.</summary>
[Dll("oleaut32.dll"), Ordinal(5)]
public static class SysReAllocStringLen
{
    public static bool Call(uint pBstr, uint s, uint length)
    {
        uint n = AllocBstr(s == 0 ? new byte[length * 2] : M.ReadBytes(s, (int)length * 2));
        FreeBstr(M.Read32(pBstr));
        M.Write32(pBstr, n);
        return n != 0;
    }
}
