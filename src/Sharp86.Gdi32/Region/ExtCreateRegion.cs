using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ExtCreateRegion
{
    public static uint Call(uint lpXform, uint nCount, uint lpRgnData)
    {
        if (lpRgnData == 0 || nCount < 32) return 0;
        uint count = M.Read32(lpRgnData + 8);
        var rects = new List<GdiRect>((int)count);
        for (uint i = 0; i < count && 32 + (i + 1) * 16 <= nCount; i++)
        {
            var r = ReadRect(lpRgnData + 32 + i * 16).Normalized();
            if (!r.IsEmpty) rects.Add(r);
        }
        var rgn = new GdiRegion(rects);
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }
}
