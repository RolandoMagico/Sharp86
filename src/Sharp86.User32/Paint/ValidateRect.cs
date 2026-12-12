using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Removes a rectangle (or everything) from the update region.</summary>
[Dll("user32.dll")]
public static class ValidateRect
{
    public static bool Call(uint hwnd, uint rect)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        Validate(w, rect != 0 ? G.ReadRect(rect) : null);
        return true;
    }
}
