using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Parses a CLSID string.</summary>
[Dll("ole32.dll")]
public static class CLSIDFromString
{
    public static uint Call(uint text, uint clsid)
    {
        if (!Guid.TryParse(U(text), out var g)) return CO_E_CLASSSTRING;
        WriteGuid(clsid, g);
        return S_OK;
    }
}
