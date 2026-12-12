using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Returns the background colour.</summary>
[Dll("comctl32.dll")]
public static class ImageList_GetBkColor
{
    public static uint Call(uint h) => List(h)?.BkColor ?? 0xFFFFFFFF;
}
