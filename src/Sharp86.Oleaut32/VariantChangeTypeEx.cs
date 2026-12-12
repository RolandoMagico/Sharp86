using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Converts a VARIANT to another type (numbers, booleans, strings).</summary>
[Dll("oleaut32.dll"), Ordinal(147)]
public static class VariantChangeTypeEx
{
    public static uint Call(uint dst, uint src, uint lcid, uint flags, uint vt) => ChangeType(dst, src, (ushort)vt);
}
