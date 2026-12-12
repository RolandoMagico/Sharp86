using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetViewportExtEx
{
    public static bool Call(uint hdc, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0) return false;
        WriteSize(psz, dc.S.VpExtX, dc.S.VpExtY);
        return true;
    }
}
