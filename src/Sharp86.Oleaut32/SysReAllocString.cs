using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Replaces a BSTR by a copy of a string.</summary>
[Dll("oleaut32.dll"), Ordinal(3)]
public static class SysReAllocString
{
    public static bool Call(uint pBstr, uint s)
    {
        uint n = s == 0 ? AllocBstr("") : AllocBstr(U(s));
        FreeBstr(M.Read32(pBstr));
        M.Write32(pBstr, n);
        return n != 0;
    }
}
