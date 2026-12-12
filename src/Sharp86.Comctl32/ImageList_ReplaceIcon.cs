using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Adds or replaces an icon (only counted).</summary>
[Dll("comctl32.dll")]
public static class ImageList_ReplaceIcon
{
    public static int Call(uint h, int index, uint icon)
    {
        var l = List(h);
        if (l == null) return -1;
        if (index < 0) return l.Count++;
        return index < l.Count ? index : -1;
    }
}
