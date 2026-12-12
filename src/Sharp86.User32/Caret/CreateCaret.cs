using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates the text cursor (not drawn headless).</summary>
[Dll("user32.dll")]
public static class CreateCaret
{
    public static bool Call(uint hwnd, uint bitmap, int width, int height) => true;
}
