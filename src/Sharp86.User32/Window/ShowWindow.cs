using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Shows, hides, minimizes or maximizes a window. Returns whether it was visible before.</summary>
[Dll("user32.dll")]
public static class ShowWindow
{
    public static bool Call(uint hwnd, int cmd) => Win(hwnd) is { } w && ShowWindowCore(w, cmd);
}
