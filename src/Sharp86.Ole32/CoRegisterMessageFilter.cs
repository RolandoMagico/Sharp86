using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Registers an IMessageFilter (it is never called: there are no other apartments).</summary>
[Dll("ole32.dll")]
public static class CoRegisterMessageFilter
{
    public static uint Call(uint filter, uint ppOld)
    {
        if (ppOld != 0) M.Write32(ppOld, 0);
        return S_OK;
    }
}
