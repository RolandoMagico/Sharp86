using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns sizes of screen and window elements for a DPI (always 96).</summary>
[Dll("user32.dll")]
public static class GetSystemMetricsForDpi
{
    public static int Call(int index, uint dpi) => SystemMetric(index);
}
