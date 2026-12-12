using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Creates a COM object. No COM servers are registered: REGDB_E_CLASSNOTREG.</summary>
[Dll("ole32.dll")]
public static class CoCreateInstance
{
    public static uint Call(uint clsid, uint outer, uint context, uint iid, uint ppv)
    {
        if (ppv != 0) M.Write32(ppv, 0);
        if (clsid != 0 && E.Options.Trace) E.Log($"[ole32] CoCreateInstance({GuidText(ReadGuid(clsid))}) -> REGDB_E_CLASSNOTREG");
        return REGDB_E_CLASSNOTREG;
    }
}
