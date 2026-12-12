using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Returns the length of a BSTR in characters.</summary>
[Dll("oleaut32.dll"), Ordinal(7)]
public static class SysStringLen
{
    public static uint Call(uint b) => b == 0 ? 0 : M.Read32(b - 4) / 2;
}
