using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Excludes the update region from a DC's clipping (SIMPLEREGION).</summary>
[Dll("user32.dll")]
public static class ExcludeUpdateRgn
{
    public static int Call(uint hdc, uint hwnd) => 2;
}
