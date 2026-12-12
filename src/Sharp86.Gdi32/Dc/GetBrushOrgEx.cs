using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetBrushOrgEx
{
    public static bool Call(uint hdc, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0) return false;
        WritePoint(ppt, dc.S.BrushOrgX, dc.S.BrushOrgY);
        return true;
    }
}
