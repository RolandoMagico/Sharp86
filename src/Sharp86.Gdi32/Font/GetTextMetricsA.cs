using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextMetricsA
{
    public static bool Call(uint hdc, uint ptm)
    {
        var dc = GetDc(hdc);
        if (dc == null || ptm == 0) return false;
        WriteTextMetrics(dc, ptm, wide: false);
        return true;
    }
}
