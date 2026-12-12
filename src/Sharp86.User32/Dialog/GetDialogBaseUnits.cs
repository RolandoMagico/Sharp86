using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the dialog base units of the system font.</summary>
[Dll("user32.dll")]
public static class GetDialogBaseUnits
{
    public static int Call() => (16 << 16) | 8;
}
