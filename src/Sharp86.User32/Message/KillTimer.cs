using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Stops a timer.</summary>
[Dll("user32.dll")]
public static class KillTimer
{
    public static bool Call(uint hwnd, uint id) => Ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id) > 0;
}
