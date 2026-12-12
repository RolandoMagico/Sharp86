using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateBrushIndirect
{
    public static uint Call(uint pLogBrush)
    {
        if (pLogBrush == 0) return 0;
        uint style = M.Read32(pLogBrush);
        uint color = M.Read32(pLogBrush + 4);
        uint hatch = M.Read32(pLogBrush + 8);
        return style switch
        {
            BS_SOLID => CreateSolidBrush.Call(color),
            BS_NULL => State.Stock[NULL_BRUSH],
            BS_HATCHED => CreateHatchBrush.Call((int)hatch, color),
            BS_PATTERN => CreatePatternBrush.Call(hatch),
            BS_DIBPATTERN or BS_DIBPATTERNPT => CreateDIBPatternBrushPt.Call(hatch, color),
            _ => CreateSolidBrush.Call(color),
        };
    }
}
