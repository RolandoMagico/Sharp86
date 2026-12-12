using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the active, focus and capture windows.</summary>
[Dll("user32.dll")]
public static class GetGUIThreadInfo
{
    public static bool Call(uint thread, uint info)
    {
        // GUITHREADINFO: cbSize, flags, hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret, rcCaret
        M.Write32(info + 8, Ui.Active);
        M.Write32(info + 12, Ui.Focus);
        M.Write32(info + 16, Ui.Capture);
        return true;
    }
}
