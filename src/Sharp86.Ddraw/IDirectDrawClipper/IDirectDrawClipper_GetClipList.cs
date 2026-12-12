using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the clip list (the window's client area in screen coordinates).</summary>
[Dll(Dll), ComMethod("IDirectDrawClipper", "GetClipList")]
public static class IDirectDrawClipper_GetClipList
{
    public static uint Call(uint self, uint rect, uint rgnData, uint pSize)
    {
        var c = Clip(self);
        if (c == null || pSize == 0) return DDERR_INVALIDPARAMS;
        G.GdiRect[] rects;
        if (c.ClipList != null) rects = c.ClipList;
        else if (U32.Win(c.Hwnd) is { } w) { var (x, y) = U32.ClientOrigin(w); rects = [new(x, y, x + w.ClientWidth, y + w.ClientHeight)]; }
        else return DDERR_NOCLIPLIST;
        if (rect != 0) { var lim = G.ReadRect(rect); rects = rects.Select(r => r.Intersect(lim)).Where(r => !r.IsEmpty).ToArray(); }
        uint size = 32 + (uint)rects.Length * 16;
        if (rgnData == 0) { M.Write32(pSize, size); return DD_OK; }
        if (M.Read32(pSize) < size) { M.Write32(pSize, size); return 0x887600B5; } // DDERR_REGIONTOOSMALL
        // RGNDATAHEADER: dwSize, iType (RDH_RECTANGLES), nCount, nRgnSize, rcBound
        M.Write32(rgnData, 32); M.Write32(rgnData + 4, 1); M.Write32(rgnData + 8, (uint)rects.Length); M.Write32(rgnData + 12, (uint)rects.Length * 16);
        var bound = rects.Length == 0 ? default : new G.GdiRect(rects.Min(r => r.Left), rects.Min(r => r.Top), rects.Max(r => r.Right), rects.Max(r => r.Bottom));
        G.WriteRect(rgnData + 16, bound);
        for (int i = 0; i < rects.Length; i++) G.WriteRect(rgnData + 32 + (uint)i * 16, rects[i]);
        return DD_OK;
    }
}
