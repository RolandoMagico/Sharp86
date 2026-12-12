using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the thread (and process) that created a window.</summary>
[Dll("user32.dll")]
public static class GetWindowThreadProcessId
{
    public static uint Call(uint hwnd, uint pProcessId)
    {
        if (Win(hwnd) == null && hwnd != DesktopHandle) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        if (pProcessId != 0) M.Write32(pProcessId, E.ProcessId);
        return E.ThreadId;
    }
}
