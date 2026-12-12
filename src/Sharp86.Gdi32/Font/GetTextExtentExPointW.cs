using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextExtentExPointW
{
    public static bool Call(uint hdc, uint pStr, int cchString, int nMaxExtent, uint lpnFit, uint alpDx, uint psz) =>
        GetTextExtentExPointA.GetExImpl(hdc, pStr, cchString, nMaxExtent, lpnFit, alpDx, psz, wide: true);
}
