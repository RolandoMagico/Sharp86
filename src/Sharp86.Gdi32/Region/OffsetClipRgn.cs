using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class OffsetClipRgn
{
    public static int Call(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null) return RGN_ERROR;
        if (dc.S.ClipRegion == null) return SIMPLEREGION;
        for (int i = 0; i < dc.S.ClipRegion.Rects.Count; i++)
            dc.S.ClipRegion.Rects[i] = dc.S.ClipRegion.Rects[i].Offset(x, y);
        return dc.S.ClipRegion.Complexity;
    }
}
