using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates a status bar at the bottom of a window.</summary>
[Dll("comctl32.dll")]
public static class CreateStatusWindowA
{
    public static uint Call(uint style, uint text, uint parent, uint id) => CreateStatus(style, A(text), parent, id, false);
}
