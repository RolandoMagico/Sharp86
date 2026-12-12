using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetRegionData
{
    public static uint Call(uint hrgn, uint count, uint pRgnData)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return 0;
        uint need = 32 + (uint)rgn.Rects.Count * 16;
        if (pRgnData == 0) return need;
        if (count < need) return 0;
        M.Write32(pRgnData + 0, 32);
        M.Write32(pRgnData + 4, 1); // RDH_RECTANGLES
        M.Write32(pRgnData + 8, (uint)rgn.Rects.Count);
        M.Write32(pRgnData + 12, (uint)rgn.Rects.Count * 16);
        WriteRect(pRgnData + 16, rgn.Bounds);
        for (int i = 0; i < rgn.Rects.Count; i++)
            WriteRect(pRgnData + 32 + (uint)i * 16, rgn.Rects[i]);
        return need;
    }
}
