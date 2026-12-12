using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Allocates a BSTR from a UTF-16 string.</summary>
[Dll("oleaut32.dll"), Ordinal(2)]
public static class SysAllocString
{
    public static uint Call(uint s) => s == 0 ? 0 : AllocBstr(U(s));
}
