using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Checks whether a data object is on the clipboard (never).</summary>
[Dll("ole32.dll")]
public static class OleIsCurrentClipboard
{
    public static uint Call(uint dataObject) => S_FALSE;
}
