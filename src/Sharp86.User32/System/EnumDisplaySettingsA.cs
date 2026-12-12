using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Returns the current display mode (ENUM_CURRENT_SETTINGS) or one of the supported modes by index.</summary>
[Dll("user32.dll")]
public static class EnumDisplaySettingsA
{
    public static bool Call(uint device, uint mode, uint devMode)
    {
        if (mode is 0xFFFFFFFF or 0xFFFFFFFE) { WriteDevMode(devMode, false); return true; }
        var modes = DisplayModes().ToList();
        if (mode >= modes.Count) return false;
        var (width, height, bpp) = modes[(int)mode];
        WriteDevMode(devMode, false, width, height, bpp);
        return true;
    }
}
