using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Initializes a VARIANT (VT_EMPTY).</summary>
[Dll("oleaut32.dll"), Ordinal(8)]
public static class VariantInit
{
    public static void Call(uint v) => M.Write16(v, VT_EMPTY);
}
