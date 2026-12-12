using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetNearestColor
{
    public static uint Call(uint hdc, uint color) => GetDc(hdc) != null ? color & 0x00FFFFFFu : CLR_INVALID;
}
