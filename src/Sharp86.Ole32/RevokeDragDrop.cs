using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Revokes a drop target.</summary>
[Dll("ole32.dll")]
public static class RevokeDragDrop
{
    public static uint Call(uint hwnd) => S_OK;
}
