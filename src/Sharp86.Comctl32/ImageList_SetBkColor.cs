using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Sets the background colour.</summary>
[Dll("comctl32.dll")]
public static class ImageList_SetBkColor
{
    public static uint Call(uint h, uint color)
    {
        var l = List(h);
        if (l == null) return 0xFFFFFFFF;
        uint old = l.BkColor;
        l.BkColor = color;
        return old;
    }
}
