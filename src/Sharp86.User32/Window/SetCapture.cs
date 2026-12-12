using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Captures the mouse for a window; the previous capture window gets WM_CAPTURECHANGED.</summary>
[Dll("user32.dll")]
public static class SetCapture
{
    public static uint Call(uint hwnd)
    {
        uint old = Ui.Capture;
        Ui.Capture = hwnd;
        // the window that loses the capture is told (MFC controls reset their "pressed" state here)
        if (old != 0 && old != hwnd && Win(old) is { } w) Send(w, WM_CAPTURECHANGED, 0, hwnd);
        if (old != hwnd) QueueMouseMove();
        return old;
    }
}
