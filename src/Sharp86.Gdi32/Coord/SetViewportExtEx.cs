using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetViewportExtEx
{
    public static bool Call(uint hdc, int x, int y, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        if (psz != 0) WriteSize(psz, dc.S.VpExtX, dc.S.VpExtY);
        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && x != 0 && y != 0)
        {
            dc.S.VpExtX = x; dc.S.VpExtY = y;
        }
        return true;
    }
}
