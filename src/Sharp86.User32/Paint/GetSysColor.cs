using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a system colour (Windows 10 defaults).</summary>
[Dll("user32.dll")]
public static class GetSysColor
{
    public static uint Call(int index) => (uint)index < (uint)SysColors.Length ? SysColors[index] : 0;
}
