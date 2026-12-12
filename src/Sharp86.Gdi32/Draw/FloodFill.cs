using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class FloodFill
{
    public static bool Call(uint hdc, int x, int y, uint color) =>
        ExtFloodFill.Call(hdc, x, y, color, ExtFloodFill.FLOODFILLBORDER);
}
