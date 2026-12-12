using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Oleaut32.Oleaut32Shared;

namespace Sharp86.Oleaut32;

/// <summary>Frees a BSTR.</summary>
[Dll("oleaut32.dll"), Ordinal(6)]
public static class SysFreeString
{
    public static void Call(uint b) => FreeBstr(b);
}
