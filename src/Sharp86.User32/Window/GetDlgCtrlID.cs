using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the control ID of a child window.</summary>
[Dll("user32.dll")]
public static class GetDlgCtrlID
{
    public static int Call(uint hwnd) => Win(hwnd) is { } w ? (int)w.Id : 0;
}
