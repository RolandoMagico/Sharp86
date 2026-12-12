using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Removes an image (or all with -1).</summary>
[Dll("comctl32.dll")]
public static class ImageList_Remove
{
    public static bool Call(uint h, int index)
    {
        var l = List(h);
        if (l == null) return false;
        if (index < 0) l.Count = 0; else if (index < l.Count) l.Count--; else return false;
        return true;
    }
}
