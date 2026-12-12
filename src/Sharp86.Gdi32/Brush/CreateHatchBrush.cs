using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateHatchBrush
{
    public static uint Call(int hatch, uint color)
    {
        var brush = new GdiBrush { Style = BS_HATCHED, Hatch = (uint)hatch, Color = color & 0x00FFFFFFu };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }
}
