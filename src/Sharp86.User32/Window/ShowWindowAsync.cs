using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Like ShowWindow (there is only one thread).</summary>
[Dll("user32.dll")]
public static class ShowWindowAsync
{
    public static bool Call(uint hwnd, int cmd) => Win(hwnd) is { } w && ShowWindowCore(w, cmd);
}
