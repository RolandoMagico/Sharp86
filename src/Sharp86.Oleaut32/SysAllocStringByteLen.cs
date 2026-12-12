using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Allocates a BSTR from bytes.</summary>
[Dll("oleaut32.dll"), Ordinal(150)]
public static class SysAllocStringByteLen
{
    public static uint Call(uint s, uint length) => AllocBstr(s == 0 ? new byte[length] : M.ReadBytes(s, (int)length));
}
