using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Allocates a BSTR of a given length.</summary>
[Dll("oleaut32.dll"), Ordinal(4)]
public static class SysAllocStringLen
{
    public static uint Call(uint s, uint length) => AllocBstr(s == 0 ? new byte[length * 2] : M.ReadBytes(s, (int)length * 2));
}
