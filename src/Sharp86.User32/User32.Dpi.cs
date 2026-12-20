using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>user32.dll: DPI awareness.</content>
public static partial class User32
{
    /// <summary>AdjustWindowRectEx for a DPI (always 96).</summary>
    [Export]
    public static bool AdjustWindowRectExForDpi(uint rect, uint style, bool menu, uint exStyle, uint dpi) => AdjustWindowRectEx(rect, style, menu, exStyle);

    /// <summary>Returns the system DPI (96 = 100 %).</summary>
    [Export]
    public static uint GetDpiForSystem() => 96;

    /// <summary>Returns the DPI of a window (96 = 100 %).</summary>
    [Export]
    public static uint GetDpiForWindow(uint hwnd) => 96;

    /// <summary>Returns sizes of screen and window elements for a DPI (always 96).</summary>
    [Export]
    public static int GetSystemMetricsForDpi(int index, uint dpi) => SystemMetric(index);

    /// <summary>Returns the DPI awareness context of the thread.</summary>
    [Export]
    public static uint GetThreadDpiAwarenessContext() => 0x12;

    /// <summary>Checks whether the process is DPI aware.</summary>
    [Export]
    public static bool IsProcessDPIAware() => true;

    [Export]
    public static bool SetProcessDPIAware() => true;

    /// <summary>Sets the DPI awareness of the process.</summary>
    [Export]
    public static bool SetProcessDpiAwarenessContext(uint context) => true;

    /// <summary>Sets the DPI awareness of the thread and returns the previous context.</summary>
    [Export]
    public static uint SetThreadDpiAwarenessContext(uint context) => 0x12;
}
