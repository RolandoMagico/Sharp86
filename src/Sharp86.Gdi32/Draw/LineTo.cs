using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class LineTo
{
    public static bool Call(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        var p1 = dc.LpToDp(x, y);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
                dc.PathPoints.Add(new PathPoint { X = p0.X, Y = p0.Y, Type = PT_MOVETO });
            dc.PathPoints.Add(new PathPoint { X = p1.X, Y = p1.Y, Type = PT_LINETO });
        }
        else
        {
            DrawLineDevice(dc, p0.X, p0.Y, p1.X, p1.Y, skipLast: true);
        }
        dc.S.CurX = x; dc.S.CurY = y;
        return true;
    }
}
