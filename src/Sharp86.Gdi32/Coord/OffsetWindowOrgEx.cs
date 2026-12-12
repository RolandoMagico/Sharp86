using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class OffsetWindowOrgEx
{
    public static bool Call(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        if (ppt != 0) WritePoint(ppt, dc.S.WinOrgX, dc.S.WinOrgY);
        dc.S.WinOrgX += x; dc.S.WinOrgY += y;
        return true;
    }
}
