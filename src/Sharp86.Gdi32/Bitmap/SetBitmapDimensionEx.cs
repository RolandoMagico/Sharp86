using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetBitmapDimensionEx
{
    public static bool Call(uint hbm, int w, int h, uint psz)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null) return false;
        if (psz != 0) WriteSize(psz, bmp.DimWidth, bmp.DimHeight);
        bmp.DimWidth = w; bmp.DimHeight = h;
        return true;
    }
}
