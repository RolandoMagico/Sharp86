using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Sets the image size (removes all images).</summary>
[Dll("comctl32.dll")]
public static class ImageList_SetIconSize
{
    public static bool Call(uint h, int cx, int cy)
    {
        var l = List(h);
        if (l == null) return false;
        l.Cx = cx; l.Cy = cy; l.Count = 0;
        return true;
    }
}
