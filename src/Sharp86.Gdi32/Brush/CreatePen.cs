using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePen
{
    public static uint Call(int style, int width, uint color)
    {
        var pen = new GdiPen { Style = (uint)style, Width = Math.Max(1, width), Color = color & 0x00FFFFFFu };
        pen.Handle = E.Handles.Add(pen);
        return pen.Handle;
    }
}
