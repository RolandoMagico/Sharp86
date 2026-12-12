using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Copies a VARIANT.</summary>
[Dll("oleaut32.dll"), Ordinal(11)]
public static class VariantCopyInd
{
    public static uint Call(uint dst, uint src) => Copy(dst, src);
}
