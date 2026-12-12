using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Releases the mouse capture; the capture window gets WM_CAPTURECHANGED.</summary>
[Dll("user32.dll")]
public static class ReleaseCapture
{
    public static bool Call()
    {
        uint old = Ui.Capture;
        Ui.Capture = 0;
        if (old != 0 && Win(old) is { } w) Send(w, WM_CAPTURECHANGED, 0, 0);
        if (old != 0) QueueMouseMove();
        return true;
    }
}
