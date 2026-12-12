using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns clipboard data of a format.</summary>
[Dll("user32.dll")]
public static class GetClipboardData
{
    public static uint Call(uint format) => Clipboard.TryGetValue(format, out uint h) ? h : 0;
}
