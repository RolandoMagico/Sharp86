using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Puts a data object on the OLE clipboard (accepted).</summary>
[Dll("ole32.dll")]
public static class OleSetClipboard
{
    public static uint Call(uint dataObject) => S_OK;
}
