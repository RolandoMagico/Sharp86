using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Activates a top-level window.</summary>
[Dll("user32.dll")]
public static class SetActiveWindow
{
    public static uint Call(uint hwnd)
    {
        uint old = Ui.Active;
        if (Win(hwnd) is { } w) Activate(w);
        return old;
    }
}
