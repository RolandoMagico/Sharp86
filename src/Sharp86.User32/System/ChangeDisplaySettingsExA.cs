using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Changes the display mode (NULL restores the desktop mode 1920x1080x32). Returns DISP_CHANGE_SUCCESSFUL or DISP_CHANGE_BADMODE.</summary>
[Dll("user32.dll")]
public static class ChangeDisplaySettingsExA
{
    public static int Call(uint device, uint devMode, uint hwnd, uint flags, uint param)
    {
        if (devMode == 0) { SetScreenMode(1920, 1080, 32); return 0; }
        uint nameSize = 32u;
        uint fields = M.Read32(devMode + nameSize + 8);
        int width = (fields & 0x80000) != 0 ? (int)M.Read32(devMode + nameSize + 76) : ScreenWidth;
        int height = (fields & 0x100000) != 0 ? (int)M.Read32(devMode + nameSize + 80) : ScreenHeight;
        int bpp = (fields & 0x40000) != 0 ? (int)M.Read32(devMode + nameSize + 72) : ScreenBpp;
        if (!IsSupportedMode(width, height, bpp)) return -2; // DISP_CHANGE_BADMODE
        if ((flags & 0x2) == 0) SetScreenMode(width, height, bpp); // CDS_TEST only checks
        return 0;
    }
}
