using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetPath
{
    public static int Call(uint hdc, uint pPts, uint pTypes, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady) return -1;
        int n = dc.PathPoints.Count;
        if (cpt == 0) return n;
        if (cpt < n || pPts == 0 || pTypes == 0) return -1;
        for (int i = 0; i < n; i++)
        {
            var pt = dc.PathPoints[i];
            var lp = dc.DpToLp(pt.X, pt.Y);
            WritePoint(pPts + (uint)i * 8, lp.X, lp.Y);
            M.Write8(pTypes + (uint)i, pt.Type);
        }
        return n;
    }
}
