using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextExtentExPointA
{
    public static bool Call(uint hdc, uint pStr, int cchString, int nMaxExtent, uint lpnFit, uint alpDx, uint psz) =>
        GetExImpl(hdc, pStr, cchString, nMaxExtent, lpnFit, alpDx, psz, wide: false);

    public static bool GetExImpl(uint hdc, uint pStr, int cchString, int nMaxExtent, uint lpnFit, uint alpDx, uint psz, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0) return false;
        string s = ReadText(pStr, cchString, wide);
        int adv = Math.Max(1, dc.S.Font.CharWidth + dc.S.TextCharExtra);
        int fit = 0;
        for (int i = 0; i < s.Length; i++)
        {
            int cur = (i + 1) * adv;
            if (alpDx != 0) M.Write32(alpDx + (uint)i * 4, (uint)cur);
            if (lpnFit != 0 && cur <= nMaxExtent) fit = i + 1;
        }
        if (lpnFit != 0) M.Write32(lpnFit, (uint)fit);
        WriteSize(psz, s.Length * adv, dc.S.Font.PixelHeight);
        return true;
    }
}
