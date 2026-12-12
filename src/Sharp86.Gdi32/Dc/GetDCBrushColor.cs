using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDCBrushColor
{
    public static uint Call(uint hdc) => GetDc(hdc)?.S.DcBrushColor ?? CLR_INVALID;
}
