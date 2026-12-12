using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class AngleArc
{
    public static bool Call(uint hdc, int x, int y, uint r, float startAngle, float sweepAngle)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var c = dc.LpToDp(x, y);
        int steps = Math.Clamp((int)Math.Ceiling(Math.Abs(sweepAngle) / 5.0), 4, 256);
        var pts = new GdiPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double a = (startAngle + sweepAngle * i / steps) * Math.PI / 180.0;
            pts[i] = new((int)Math.Round(c.X + r * Math.Cos(a)), (int)Math.Round(c.Y - r * Math.Sin(a)));
        }
        var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
                dc.PathPoints.Add(new PathPoint { X = cur.X, Y = cur.Y, Type = PT_MOVETO });
            RecordPathPolyline(dc, pts, closed: false, moveFirst: false);
        }
        else
        {
            DrawLineDevice(dc, cur.X, cur.Y, pts[0].X, pts[0].Y);
            DrawPolylineDevice(dc, pts, closed: false);
        }
        var endLp = dc.DpToLp(pts[^1].X, pts[^1].Y);
        dc.S.CurX = endLp.X; dc.S.CurY = endLp.Y;
        return true;
    }
}
