using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ScaleWindowExtEx
{
    public static bool Call(uint hdc, int xn, int xd, int yn, int yd, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || xd == 0 || yd == 0) return false;
        if (psz != 0) WriteSize(psz, dc.S.WinExtX, dc.S.WinExtY);
        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && xn != 0 && yn != 0)
        {
            dc.S.WinExtX = dc.S.WinExtX * xn / xd;
            dc.S.WinExtY = dc.S.WinExtY * yn / yd;
        }
        return true;
    }
}
