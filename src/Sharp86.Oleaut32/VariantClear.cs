using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Clears a VARIANT (frees a BSTR, releases an object).</summary>
[Dll("oleaut32.dll"), Ordinal(9)]
public static class VariantClear
{
    public static uint Call(uint v) => Clear(v);
}
