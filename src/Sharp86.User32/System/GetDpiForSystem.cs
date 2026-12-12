using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the system DPI (96 = 100 %).</summary>
[Dll("user32.dll")]
public static class GetDpiForSystem
{
    public static uint Call() => 96;
}
