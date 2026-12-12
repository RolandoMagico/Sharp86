using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class OffsetViewportOrgEx
{
    public static bool Call(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        if (ppt != 0) WritePoint(ppt, dc.S.VpOrgX, dc.S.VpOrgY);
        dc.S.VpOrgX += x; dc.S.VpOrgY += y;
        return true;
    }
}
