using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class MoveToEx
{
    public static bool Call(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        if (ppt != 0) WritePoint(ppt, dc.S.CurX, dc.S.CurY);
        dc.S.CurX = x; dc.S.CurY = y;
        if (dc.PathOpen)
        {
            var dp = dc.LpToDp(x, y);
            dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_MOVETO });
        }
        return true;
    }
}
