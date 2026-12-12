using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetPixelV
{
    public static bool Call(uint hdc, int x, int y, uint color) => SetPixel.Call(hdc, x, y, color) != CLR_INVALID;
}
