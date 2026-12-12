using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the window that opened the clipboard.</summary>
[Dll("user32.dll")]
public static class GetOpenClipboardWindow
{
    public static uint Call() => 0;
}
