using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the length of a window's text (WM_GETTEXTLENGTH).</summary>
[Dll("user32.dll")]
public static class GetWindowTextLengthA
{
    public static int Call(uint hwnd) => Win(hwnd) is { } w ? (int)Send(w, WM_GETTEXTLENGTH, 0, 0, false) : 0;
}
