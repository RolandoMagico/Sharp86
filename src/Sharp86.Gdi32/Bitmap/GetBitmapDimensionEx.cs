using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetBitmapDimensionEx
{
    public static bool Call(uint hbm, uint psz)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || psz == 0) return false;
        WriteSize(psz, bmp.DimWidth, bmp.DimHeight);
        return true;
    }
}
