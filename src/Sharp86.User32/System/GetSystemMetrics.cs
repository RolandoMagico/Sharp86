using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns sizes of screen and window elements (Windows 10 defaults, 1920x1080 screen).</summary>
[Dll("user32.dll")]
public static class GetSystemMetrics
{
    public static int Call(int index) => SystemMetric(index);
}
