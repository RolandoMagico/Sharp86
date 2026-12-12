using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Initializes OLE (COM, clipboard, drag and drop).</summary>
[Dll("ole32.dll")]
public static class OleInitialize
{
    public static uint Call(uint reserved) => InitCount++ == 0 ? S_OK : S_FALSE;
}
