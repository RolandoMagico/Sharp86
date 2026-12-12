using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Translates key messages into WM_CHAR (there is no keyboard input headless).</summary>
[Dll("user32.dll")]
public static class TranslateMessage
{
    public static bool Call(uint pMsg) => false;
}
