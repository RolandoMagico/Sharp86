using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the next message without waiting (PM_REMOVE takes it out of the queue).</summary>
[Dll("user32.dll")]
public static class PeekMessageA
{
    public static bool Call(uint pMsg, uint hwnd, uint min, uint max, uint flags)
    {
        E.Async.Service();
        if (!TryGetMessage(hwnd, min, max, (flags & PM_REMOVE) != 0, out var m)) return false;
        WriteMsg(pMsg, m);
    GetMessageHook(pMsg, (flags & PM_REMOVE) != 0);
        return true;
    }
}
