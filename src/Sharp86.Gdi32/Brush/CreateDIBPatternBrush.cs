using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateDIBPatternBrush
{
    public static uint Call(uint hPackedDib, uint usage) => CreateDIBPatternBrushPt.Call(hPackedDib, usage);
}
