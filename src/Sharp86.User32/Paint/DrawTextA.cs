using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws formatted text in a rectangle (alignment, word wrap, DT_CALCRECT).</summary>
[Dll("user32.dll")]
public static class DrawTextA
{
    public static int Call(uint hdc, uint text, int count, uint rect, uint format) => DrawTextCore(hdc, count < 0 ? ReadText(text, false) : (false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]), rect, format);
}
