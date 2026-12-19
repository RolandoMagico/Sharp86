using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: monitors and display modes.</content>
public static partial class User32
{
    public static readonly int[] DisplayDepths = [8, 16, 32];

    /// <summary>The current display mode (changed by ChangeDisplaySettings and DirectDraw's SetDisplayMode).</summary>
    public static int ScreenWidth = 1920;
    public static int ScreenHeight = 1080;
    public static int ScreenBpp = 32;

    private static readonly (int W, int H)[] StandardSizes = [
        (320, 200), (320, 240), (640, 400), (640, 480), (800, 600), (1024, 768),
        (1152, 864), (1280, 720), (1280, 800), (1280, 1024), (1366, 768), (1440, 900), (1600, 900), (1680, 1050), (1920, 1080),
        (1920, 1200), (2560, 1080), (2560, 1440), (2560, 1600), (3440, 1440), (3840, 2160),
    ];

    /// <summary>Called before a screenshot is taken, so that e.g. DirectDraw can copy its primary surface into the window.</summary>
    public static event Action? BeforeScreenshot;

    /// <summary>Gets the width of the (virtual) monitor: its native mode, the largest one offered.</summary>
    public static int DesktopWidth { get; private set; } = 1920;

    public static int DesktopHeight { get; private set; } = 1080;

    /// <summary>Gets the display modes the (virtual) monitor offers, each with 8, 16 and 32 bits per pixel.</summary>
    public static (int W, int H)[] DisplaySizes { get; private set; } = BuildSizes(1920, 1080);

    /// <summary>
    /// Sets the size of the virtual monitor (--screen or the size of the Mac's display): the desktop starts in this
    /// mode and it is the largest mode programs can choose, like a monitor's native resolution.
    /// </summary>
    public static void SetDesktopSize(int w, int h)
    {
        DesktopWidth = ScreenWidth = w;
        DesktopHeight = ScreenHeight = h;
        DisplaySizes = BuildSizes(w, h);
    }

    public static IEnumerable<(int W, int H, int Bpp)> DisplayModes() =>
        from bpp in DisplayDepths from s in DisplaySizes select (s.W, s.H, bpp);

    /// <summary>
    /// Modes a program may set: the listed ones and also the standard sizes above the native size (a setting saved on
    /// a larger display keeps working; the host scales the picture anyway).
    /// </summary>
    public static bool IsSupportedMode(int w, int h, int bpp) =>
        DisplayDepths.Contains(bpp) && (DisplaySizes.Contains((w, h)) || StandardSizes.Contains((w, h)));

    /// <summary>Changes the display mode; top-level windows are told with WM_DISPLAYCHANGE.</summary>
    public static void SetScreenMode(int w, int h, int bpp)
    {
        if (w == ScreenWidth && h == ScreenHeight && bpp == ScreenBpp)
        {
            return;
        }

        ScreenWidth = w;
        ScreenHeight = h;
        ScreenBpp = bpp;
        Trace($"display mode {w}x{h}x{bpp}");
        foreach (var t in Ui.TopLevel.ToArray())
        {
            Send(t, 0x7E /* WM_DISPLAYCHANGE */, (uint)bpp, (uint)(w & 0xFFFF) | ((uint)h << 16));
        }
    }

    public static void RaiseBeforeScreenshot() => BeforeScreenshot?.Invoke();

    /// <summary>Fills a DEVMODE with a display mode (default: the current one), 60 Hz.</summary>
    public static void WriteDevMode(uint dm, bool wide) => WriteDevMode(dm, wide, ScreenWidth, ScreenHeight, ScreenBpp);

    public static void WriteDevMode(uint dm, bool wide, int width, int height, int bpp)
    {
        uint name = wide ? 64u : 32u;
        ushort size = M.Read16(dm + name + 4);
        if (size == 0)
        {
            size = (ushort)(wide ? 220 : 156);
        }

        M.Fill(dm, 0, size);
        WriteText(dm, "Sharp86 Display", 32, wide);
        M.Write16(dm + name, 0x0401);                // dmSpecVersion
        M.Write16(dm + name + 4, size);               // dmSize
        M.Write32(dm + name + 8, 0x5C0000);           // dmFields: BITSPERPEL | PELSWIDTH | PELSHEIGHT | DISPLAYFREQUENCY
        M.Write32(dm + name + 72, (uint)bpp);         // dmBitsPerPel
        M.Write32(dm + name + 76, (uint)width);       // dmPelsWidth
        M.Write32(dm + name + 80, (uint)height);      // dmPelsHeight
        M.Write32(dm + name + 88, 60);                // dmDisplayFrequency
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Changes the display mode (NULL restores the desktop mode 1920x1080x32). Returns DISP_CHANGE_SUCCESSFUL or DISP_CHANGE_BADMODE.</summary>
    [Export]
    public static int ChangeDisplaySettingsA(uint devMode, uint flags)
    {
        if (devMode == 0)
        {
            SetScreenMode(1920, 1080, 32);
            return 0;
        }

        uint nameSize = 32u;
        uint fields = M.Read32(devMode + nameSize + 8);
        int width = (fields & 0x80000) != 0 ? (int)M.Read32(devMode + nameSize + 76) : ScreenWidth;
        int height = (fields & 0x100000) != 0 ? (int)M.Read32(devMode + nameSize + 80) : ScreenHeight;
        int bpp = (fields & 0x40000) != 0 ? (int)M.Read32(devMode + nameSize + 72) : ScreenBpp;
        if (!IsSupportedMode(width, height, bpp))
        {
            return -2; // DISP_CHANGE_BADMODE
        }

        if ((flags & 0x2) == 0)
        {
            SetScreenMode(width, height, bpp); // CDS_TEST only checks
        }

        return 0;
    }

    /// <summary>Changes the display mode (NULL restores the desktop mode 1920x1080x32). Returns DISP_CHANGE_SUCCESSFUL or DISP_CHANGE_BADMODE.</summary>
    [Export]
    public static int ChangeDisplaySettingsExA(uint device, uint devMode, uint hwnd, uint flags, uint param)
    {
        if (devMode == 0)
        {
            SetScreenMode(1920, 1080, 32);
            return 0;
        }

        uint nameSize = 32u;
        uint fields = M.Read32(devMode + nameSize + 8);
        int width = (fields & 0x80000) != 0 ? (int)M.Read32(devMode + nameSize + 76) : ScreenWidth;
        int height = (fields & 0x100000) != 0 ? (int)M.Read32(devMode + nameSize + 80) : ScreenHeight;
        int bpp = (fields & 0x40000) != 0 ? (int)M.Read32(devMode + nameSize + 72) : ScreenBpp;
        if (!IsSupportedMode(width, height, bpp))
        {
            return -2; // DISP_CHANGE_BADMODE
        }

        if ((flags & 0x2) == 0)
        {
            SetScreenMode(width, height, bpp); // CDS_TEST only checks
        }

        return 0;
    }

    /// <summary>Changes the display mode (NULL restores the desktop mode 1920x1080x32). Returns DISP_CHANGE_SUCCESSFUL or DISP_CHANGE_BADMODE.</summary>
    [Export]
    public static int ChangeDisplaySettingsExW(uint device, uint devMode, uint hwnd, uint flags, uint param)
    {
        if (devMode == 0)
        {
            SetScreenMode(1920, 1080, 32);
            return 0;
        }

        uint nameSize = 64u;
        uint fields = M.Read32(devMode + nameSize + 8);
        int width = (fields & 0x80000) != 0 ? (int)M.Read32(devMode + nameSize + 76) : ScreenWidth;
        int height = (fields & 0x100000) != 0 ? (int)M.Read32(devMode + nameSize + 80) : ScreenHeight;
        int bpp = (fields & 0x40000) != 0 ? (int)M.Read32(devMode + nameSize + 72) : ScreenBpp;
        if (!IsSupportedMode(width, height, bpp))
        {
            return -2; // DISP_CHANGE_BADMODE
        }

        if ((flags & 0x2) == 0)
        {
            SetScreenMode(width, height, bpp); // CDS_TEST only checks
        }

        return 0;
    }

    /// <summary>Changes the display mode (NULL restores the desktop mode 1920x1080x32). Returns DISP_CHANGE_SUCCESSFUL or DISP_CHANGE_BADMODE.</summary>
    [Export]
    public static int ChangeDisplaySettingsW(uint devMode, uint flags)
    {
        if (devMode == 0)
        {
            SetScreenMode(1920, 1080, 32);
            return 0;
        }

        uint nameSize = 64u;
        uint fields = M.Read32(devMode + nameSize + 8);
        int width = (fields & 0x80000) != 0 ? (int)M.Read32(devMode + nameSize + 76) : ScreenWidth;
        int height = (fields & 0x100000) != 0 ? (int)M.Read32(devMode + nameSize + 80) : ScreenHeight;
        int bpp = (fields & 0x40000) != 0 ? (int)M.Read32(devMode + nameSize + 72) : ScreenBpp;
        if (!IsSupportedMode(width, height, bpp))
        {
            return -2; // DISP_CHANGE_BADMODE
        }

        if ((flags & 0x2) == 0)
        {
            SetScreenMode(width, height, bpp); // CDS_TEST only checks
        }

        return 0;
    }

    /// <summary>Returns the display adapter (one).</summary>
    [Export]
    public static bool EnumDisplayDevicesA(uint device, uint index, uint dd, uint flags)
    {
        if (index > 0)
        {
            return false;
        }

        // DISPLAY_DEVICE: cb, DeviceName[32], DeviceString[128], StateFlags, DeviceID[128], DeviceKey[128]
        uint cs = false ? 2u : 1u;
        WriteText(dd + 4, @"\\.\DISPLAY1", 32, false);
        WriteText(dd + 4 + (32 * cs), "Sharp86 Display", 128, false);
        M.Write32(dd + 4 + (160 * cs), 0x5); // ATTACHED_TO_DESKTOP | PRIMARY_DEVICE
        return true;
    }

    /// <summary>Returns the display adapter (one).</summary>
    [Export]
    public static bool EnumDisplayDevicesW(uint device, uint index, uint dd, uint flags)
    {
        if (index > 0)
        {
            return false;
        }

        // DISPLAY_DEVICE: cb, DeviceName[32], DeviceString[128], StateFlags, DeviceID[128], DeviceKey[128]
        uint cs = true ? 2u : 1u;
        WriteText(dd + 4, @"\\.\DISPLAY1", 32, true);
        WriteText(dd + 4 + (32 * cs), "Sharp86 Display", 128, true);
        M.Write32(dd + 4 + (160 * cs), 0x5); // ATTACHED_TO_DESKTOP | PRIMARY_DEVICE
        return true;
    }

    /// <summary>Calls a callback for every monitor (one).</summary>
    [Export]
    public static bool EnumDisplayMonitors(uint hdc, uint clip, uint proc, uint lParam)
    {
        uint rect = E.ProcessHeap.Alloc(16);
        Gdi32.WriteRect(rect, new(0, 0, 1920, 1080));
        E.CallGuest(proc, MonitorHandle, hdc, rect, lParam);
        E.ProcessHeap.Free(rect);
        return true;
    }

    /// <summary>Returns the current display mode (ENUM_CURRENT_SETTINGS) or one of the supported modes by index.</summary>
    [Export]
    public static bool EnumDisplaySettingsA(uint device, uint mode, uint devMode)
    {
        if (mode is 0xFFFFFFFF or 0xFFFFFFFE)
        {
            WriteDevMode(devMode, false);
            return true;
        }

        var modes = DisplayModes().ToList();
        if (mode >= modes.Count)
        {
            return false;
        }

        var (width, height, bpp) = modes[(int)mode];
        WriteDevMode(devMode, false, width, height, bpp);
        return true;
    }

    /// <summary>Returns the display mode (1920x1080, 32 bit, 60 Hz).</summary>
    [Export]
    public static bool EnumDisplaySettingsExA(uint device, uint mode, uint devMode, uint flags) => EnumDisplaySettingsA(device, mode, devMode);

    /// <summary>Returns the display mode (1920x1080, 32 bit, 60 Hz).</summary>
    [Export]
    public static bool EnumDisplaySettingsExW(uint device, uint mode, uint devMode, uint flags) => EnumDisplaySettingsW(device, mode, devMode);

    /// <summary>Returns the current display mode (ENUM_CURRENT_SETTINGS) or one of the supported modes by index.</summary>
    [Export]
    public static bool EnumDisplaySettingsW(uint device, uint mode, uint devMode)
    {
        if (mode is 0xFFFFFFFF or 0xFFFFFFFE)
        {
            WriteDevMode(devMode, true);
            return true;
        }

        var modes = DisplayModes().ToList();
        if (mode >= modes.Count)
        {
            return false;
        }

        var (width, height, bpp) = modes[(int)mode];
        WriteDevMode(devMode, true, width, height, bpp);
        return true;
    }

    /// <summary>Returns the size and work area of the monitor.</summary>
    [Export]
    public static bool GetMonitorInfoA(uint monitor, uint info)
    {
        // MONITORINFO(EX): cbSize, rcMonitor, rcWork, dwFlags [, szDevice]
        uint size = M.Read32(info);
        Gdi32.WriteRect(info + 4, new(0, 0, 1920, 1080));
        Gdi32.WriteRect(info + 20, new(0, 0, 1920, 1040));
        M.Write32(info + 36, 1); // MONITORINFOF_PRIMARY
        if (size >= (false ? 104u : 72u))
        {
            WriteText(info + 40, @"\\.\DISPLAY1", 32, false);
        }

        return true;
    }

    /// <summary>Returns the size and work area of the monitor.</summary>
    [Export]
    public static bool GetMonitorInfoW(uint monitor, uint info)
    {
        // MONITORINFO(EX): cbSize, rcMonitor, rcWork, dwFlags [, szDevice]
        uint size = M.Read32(info);
        Gdi32.WriteRect(info + 4, new(0, 0, 1920, 1080));
        Gdi32.WriteRect(info + 20, new(0, 0, 1920, 1040));
        M.Write32(info + 36, 1); // MONITORINFOF_PRIMARY
        if (size >= (true ? 104u : 72u))
        {
            WriteText(info + 40, @"\\.\DISPLAY1", 32, true);
        }

        return true;
    }

    /// <summary>Returns the monitor at a point (there is one monitor).</summary>
    [Export]
    public static uint MonitorFromPoint(int x, int y, uint flags) => MonitorHandle;

    /// <summary>Returns the monitor of a rectangle (there is one monitor).</summary>
    [Export]
    public static uint MonitorFromRect(uint rect, uint flags) => MonitorHandle;

    /// <summary>Returns the monitor of a window (there is one monitor).</summary>
    [Export]
    public static uint MonitorFromWindow(uint hwnd, uint flags) => MonitorHandle;

    // ------------------------------------------------------------------ private helpers

    private static (int W, int H)[] BuildSizes(int w, int h) =>
        StandardSizes.Where(s => s.W <= w && s.H <= h).Append((W: w, H: h)).Distinct().OrderBy(s => s.W).ThenBy(s => s.H).ToArray();
}
