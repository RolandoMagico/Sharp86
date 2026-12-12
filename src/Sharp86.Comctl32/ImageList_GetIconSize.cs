using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Returns the image size.</summary>
[Dll("comctl32.dll")]
public static class ImageList_GetIconSize
{
    public static bool Call(uint h, uint pcx, uint pcy)
    {
        var l = List(h);
        if (l == null) return false;
        if (pcx != 0) M.Write32(pcx, (uint)l.Cx);
        if (pcy != 0) M.Write32(pcy, (uint)l.Cy);
        return true;
    }
}
