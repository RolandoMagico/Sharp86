using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ExtCreatePen
{
    public static uint Call(uint penStyle, uint width, uint pLogBrush, uint styleCount, uint pStyle)
    {
        if (pLogBrush == 0) return 0;
        uint lbStyle = M.Read32(pLogBrush);
        uint lbColor = M.Read32(pLogBrush + 4);
        uint lbHatch = M.Read32(pLogBrush + 8);
        var pen = new GdiPen
        {
            Style = penStyle,
            Width = (int)Math.Max(1u, width),
            Color = lbColor & 0x00FFFFFFu,
            IsExt = true,
            BrushStyle = lbStyle,
            Hatch = lbHatch
        };
        pen.Handle = E.Handles.Add(pen);
        return pen.Handle;
    }
}
