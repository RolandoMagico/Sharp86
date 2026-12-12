using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the foreground window (the active window of this process).</summary>
[Dll("user32.dll")]
public static class GetForegroundWindow
{
    public static uint Call() => Ui.Active;
}
