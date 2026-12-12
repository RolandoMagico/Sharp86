using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies the class name of a window.</summary>
[Dll("user32.dll")]
public static class GetClassNameA
{
    public static int Call(uint hwnd, uint buf, int max) => Win(hwnd) is { } w ? WriteText(buf, w.Class.Name, (uint)Math.Max(0, max), false) : (int)Fail(ERROR_INVALID_WINDOW_HANDLE);
}
