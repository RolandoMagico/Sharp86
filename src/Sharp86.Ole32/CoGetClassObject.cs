using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Returns the class factory of a COM class (none are registered).</summary>
[Dll("ole32.dll")]
public static class CoGetClassObject
{
    public static uint Call(uint clsid, uint context, uint serverInfo, uint iid, uint ppv)
    {
        if (ppv != 0) M.Write32(ppv, 0);
        return REGDB_E_CLASSNOTREG;
    }
}
