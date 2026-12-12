using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetOutlineTextMetricsA
{
    public static uint Call(uint hdc, uint cbData, uint potm) => GetOtmImpl(hdc, cbData, potm, wide: false);

    public static uint GetOtmImpl(uint hdc, uint cbData, uint potm, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        uint need = wide ? 212u : 208u;
        if (potm == 0) return need;
        if (cbData < need) return 0;
        M.Fill(potm, 0, need);
        M.Write32(potm + 0, need);
        WriteTextMetrics(dc, potm + 4, wide);
        return need;
    }
}
