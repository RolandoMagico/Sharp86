using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Shows a property sheet (not available headless: -1).</summary>
[Dll("comctl32.dll")]
public static class PropertySheetA
{
    public static int Call(uint header) => -1;
}
