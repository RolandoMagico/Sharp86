using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads a named value attached to a window.</summary>
[Dll("user32.dll")]
public static class GetPropA
{
    public static uint Call(uint hwnd, uint name) => Win(hwnd) is { } w && w.Props.TryGetValue((name >> 16) == 0 ? "#" + name : ReadText(name, false), out uint v) ? v : 0;
}
