using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls a callback for every child window (recursively).</summary>
[Dll("user32.dll")]
public static class EnumChildWindows
{
    public static bool Call(uint parent, uint proc, uint lParam)
    {
        var p = Win(parent);
        var list = p != null ? Tree(p).Skip(1).ToArray() : AllWindows().Where(w => w.IsChildWindow).ToArray();
        foreach (var w in list)
            if (!w.Destroyed && E.CallGuest(proc, w.Handle, lParam) == 0) break;
        return true;
    }
}
