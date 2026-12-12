using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Fills a rectangle with a brush (or a system colour index + 1).</summary>
[Dll("user32.dll")]
public static class FillRect
{
    public static int Call(uint hdc, uint rect, uint brush) => FillRectCore(hdc, G.ReadRect(rect), brush) ? 1 : 0;
}
