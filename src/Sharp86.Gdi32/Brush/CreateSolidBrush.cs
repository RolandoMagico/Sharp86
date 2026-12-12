using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateSolidBrush
{
    public static uint Call(uint color)
    {
        var brush = new GdiBrush { Style = BS_SOLID, Color = color & 0x00FFFFFFu };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }
}
