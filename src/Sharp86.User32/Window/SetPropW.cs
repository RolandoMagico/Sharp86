using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Attaches a named value to a window.</summary>
[Dll("user32.dll")]
public static class SetPropW
{
    public static bool Call(uint hwnd, uint name, uint value)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        w.Props[(name >> 16) == 0 ? "#" + name : ReadText(name, true)] = value;
        return true;
    }
}
