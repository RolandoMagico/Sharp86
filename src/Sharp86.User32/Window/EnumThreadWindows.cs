using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls a callback for every top-level window of a thread (there is only one thread).</summary>
[Dll("user32.dll")]
public static class EnumThreadWindows
{
    public static bool Call(uint threadId, uint proc, uint lParam)
    {
        foreach (var w in Ui.TopLevel.ToArray())
            if (!w.Destroyed && E.CallGuest(proc, w.Handle, lParam) == 0) break;
        return true;
    }
}
