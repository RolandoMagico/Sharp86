using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Returns the data object on the OLE clipboard (none).</summary>
[Dll("ole32.dll")]
public static class OleGetClipboard
{
    public static uint Call(uint ppDataObject)
    {
        if (ppDataObject != 0) M.Write32(ppDataObject, 0);
        return E_FAIL;
    }
}
