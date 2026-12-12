using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetOutlineTextMetricsW
{
    public static uint Call(uint hdc, uint cbData, uint potm) => GetOutlineTextMetricsA.GetOtmImpl(hdc, cbData, potm, wide: true);
}
