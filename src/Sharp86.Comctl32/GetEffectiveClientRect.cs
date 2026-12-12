using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Returns the client area not covered by status bars and toolbars (the whole client area).</summary>
[Dll("comctl32.dll")]
public static class GetEffectiveClientRect
{
    public static void Call(uint hwnd, uint rect, uint info) { Sharp86.User32.GetClientRect.Call(hwnd, rect); }
}
