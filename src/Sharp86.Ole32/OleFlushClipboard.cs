using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Renders the OLE clipboard data and releases the data object.</summary>
[Dll("ole32.dll")]
public static class OleFlushClipboard
{
    public static uint Call() => S_OK;
}
