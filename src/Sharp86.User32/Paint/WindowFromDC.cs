using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the window a DC belongs to.</summary>
[Dll("user32.dll")]
public static class WindowFromDC
{
    public static uint Call(uint hdc) => Ui.WindowDcs.TryGetValue(hdc, out var w) ? w.Handle : 0;
}
