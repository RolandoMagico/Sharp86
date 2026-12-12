using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Puts a message into the queue.</summary>
[Dll("user32.dll")]
public static class PostMessageA
{
    public static bool Call(uint hwnd, uint msg, uint wp, uint lp)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel) Post(t.Handle, msg, wp, lp);
            return true;
        }
        if (hwnd != 0 && Win(hwnd) == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        Post(hwnd, msg, wp, lp);
        return true;
    }
}
