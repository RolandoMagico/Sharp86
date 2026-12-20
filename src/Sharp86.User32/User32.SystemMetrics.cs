using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: system metrics, parameters and desktops.</content>
public static partial class User32
{
    /// <summary>GetSystemMetrics values of Windows 10 at 100 % on a 1920x1080 screen.</summary>
    public static int SystemMetric(int index) => index switch
    {
        0 => ScreenWidth,
        1 => ScreenHeight,  // SM_CXSCREEN, SM_CYSCREEN
        2 => 17,
        3 => 17,                     // SM_CXVSCROLL, SM_CYHSCROLL
        4 => 23,                              // SM_CYCAPTION
        5 => 1,
        6 => 1,                       // SM_CXBORDER, SM_CYBORDER
        7 => 3,
        8 => 3,                       // SM_CXDLGFRAME, SM_CYDLGFRAME
        9 => 17,
        10 => 17,                    // SM_CYVTHUMB, SM_CXHTHUMB
        11 => 32,
        12 => 32,                   // SM_CXICON, SM_CYICON
        13 => 32,
        14 => 32,                   // SM_CXCURSOR, SM_CYCURSOR
        15 => 20,                             // SM_CYMENU
        16 => ScreenWidth,
        17 => ScreenHeight - 63, // SM_CXFULLSCREEN, SM_CYFULLSCREEN
        19 => 1,                              // SM_MOUSEPRESENT
        20 => 17,
        21 => 17,                   // SM_CYVSCROLL, SM_CXHSCROLL
        28 => 136,
        29 => 39,                  // SM_CXMIN, SM_CYMIN
        30 => 36,
        31 => 22,                   // SM_CXSIZE, SM_CYSIZE
        32 => 4,
        33 => 4,                     // SM_CXFRAME, SM_CYFRAME
        34 => 136,
        35 => 39,                  // SM_CXMINTRACK, SM_CYMINTRACK
        36 => 4,
        37 => 4,                     // SM_CXDOUBLECLK, SM_CYDOUBLECLK
        38 => 75,
        39 => 75,                   // SM_CXICONSPACING, SM_CYICONSPACING
        43 => 3,                              // SM_CMOUSEBUTTONS
        45 => 2,
        46 => 2,                     // SM_CXEDGE, SM_CYEDGE
        49 => 16,
        50 => 16,                   // SM_CXSMICON, SM_CYSMICON
        51 => 23,                             // SM_CYSMCAPTION
        52 => 22,
        53 => 22,                   // SM_CXSMSIZE, SM_CYSMSIZE
        54 => 19,
        55 => 19,                   // SM_CXMENUSIZE, SM_CYMENUSIZE
        59 => 1936,
        60 => 1096,               // SM_CXMAXTRACK, SM_CYMAXTRACK
        61 => 1936,
        62 => 1056,               // SM_CXMAXIMIZED, SM_CYMAXIMIZED
        63 => 1,                              // SM_NETWORK
        67 => 0,                              // SM_CLEANBOOT
        68 => 4,
        69 => 4,                     // SM_CXDRAG, SM_CYDRAG
        71 => 13,
        72 => 13,                   // SM_CXMENUCHECK, SM_CYMENUCHECK
        75 => 1,                              // SM_MOUSEWHEELPRESENT
        76 => 0,
        77 => 0,                     // SM_XVIRTUALSCREEN, SM_YVIRTUALSCREEN
        78 => ScreenWidth,
        79 => ScreenHeight, // SM_CXVIRTUALSCREEN, SM_CYVIRTUALSCREEN
        80 => 1,                              // SM_CMONITORS
        81 => 1,                              // SM_SAMEDISPLAYFORMAT
        92 => 4,                              // SM_CXPADDEDBORDER
        _ => 0,
    };

    /// <summary>SystemParametersInfo: the settings programs commonly read.</summary>
    public static bool SystemParametersCore(uint action, uint param, uint pv, bool wide)
    {
        switch (action)
        {
            case 0x30: // SPI_GETWORKAREA
                Gdi32.WriteRect(pv, new(0, 0, 1920, 1040));
                return true;
            case 0x29: // SPI_GETNONCLIENTMETRICS
                {
                    uint lf = wide ? 92u : 60u;
                    var font = (Gdi32.GdiFont)E.Handles.Get(Gdi32.State.Stock[Gdi32.DEFAULT_GUI_FONT])!;
                    uint size = M.Read32(pv);
                    M.Fill(pv + 4, 0, Math.Max(size, 4) - 4);
                    uint p = pv + 4;
                    foreach (var v in new uint[] { 1, 17, 17, 22, 22 })
                    {
                        M.Write32(p, v);
                        p += 4;
                    }

                    Gdi32.WriteLogFont(font, p, wide);
                    p += lf;                         // lfCaptionFont
                    M.Write32(p, 22);
                    M.Write32(p + 4, 22);
                    p += 8;
                    Gdi32.WriteLogFont(font, p, wide);
                    p += lf;                         // lfSmCaptionFont
                    M.Write32(p, 19);
                    M.Write32(p + 4, 19);
                    p += 8;
                    Gdi32.WriteLogFont(font, p, wide);
                    p += lf;                         // lfMenuFont
                    Gdi32.WriteLogFont(font, p, wide);
                    p += lf;                         // lfStatusFont
                    Gdi32.WriteLogFont(font, p, wide);
                    p += lf;                         // lfMessageFont
                    if (size >= p - pv + 4)
                    {
                        M.Write32(p, 4);                         // iPaddedBorderWidth
                    }

                    return true;
                }

            case 0x1F: // SPI_GETICONTITLELOGFONT
                Gdi32.WriteLogFont((Gdi32.GdiFont)E.Handles.Get(Gdi32.State.Stock[Gdi32.DEFAULT_GUI_FONT])!, pv, wide);
                return true;
            case 0x0D:
                if (pv != 0)
                {
                    M.Write32(pv, 75);
                }

                return true;           // SPI_ICONHORIZONTALSPACING
            case 0x0E:
                if (pv != 0)
                {
                    M.Write32(pv, 1000);
                }

                return true;         // SPI_GETSCREENSAVETIMEOUT
            case 0x16:
                if (pv != 0)
                {
                    M.Write32(pv, 1);
                }

                return true;            // SPI_GETKEYBOARDDELAY
            case 0x0A:
                if (pv != 0)
                {
                    M.Write32(pv, 31);
                }

                return true;           // SPI_GETKEYBOARDSPEED
            case 0x68:
                if (pv != 0)
                {
                    M.Write32(pv, 3);
                }

                return true;            // SPI_GETWHEELSCROLLLINES
            case 0x70:
                if (pv != 0)
                {
                    M.Write32(pv, 10);
                }

                return true;           // SPI_GETMOUSESPEED
            case 0x1024:
                if (pv != 0)
                {
                    M.Write32(pv, 1);
                }

                return true;          // SPI_GETDROPSHADOW
            case 0x100A or 0x1018 or 0x1042:
                if (pv != 0)
                {
                    M.Write32(pv, 1);
                }

                return true; // animations, gradient captions
            case 0x4A:
                if (pv != 0)
                {
                    M.Write32(pv, 0);
                }

                return true;            // SPI_GETFONTSMOOTHING (FALSE: bitmap font)
            case 0x2C: // SPI_GETICONMETRICS
                {
                    uint size = M.Read32(pv);
                    M.Fill(pv + 4, 0, Math.Max(size, 4) - 4);
                    M.Write32(pv + 4, 75);
                    M.Write32(pv + 8, 75);
                    M.Write32(pv + 12, 1);
                    Gdi32.WriteLogFont((Gdi32.GdiFont)E.Handles.Get(Gdi32.State.Stock[Gdi32.DEFAULT_GUI_FONT])!, pv + 16, wide);
                    return true;
                }

            default:
                // other SPI_GET* actions store a BOOL/UINT; SPI_SET* actions are accepted
                bool isGet = (action < 0x2000 && (action & 1) == 0) || (action is >= 0x1000 and < 0x2000 && (action & 1) == 0);
                if (isGet && pv != 0 && param <= 4)
                {
                    M.Write32(pv, 0);
                }

                return true;
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Closes a desktop handle.</summary>
    [Export]
    public static bool CloseDesktop(uint desktop) => true;

    [Export]
    public static uint GetProcessWindowStation() => 0x30000;

    /// <summary>Returns the shell's desktop window.</summary>
    [Export]
    public static uint GetShellWindow() => DesktopHandle;

    /// <summary>Returns sizes of screen and window elements (Windows 10 defaults, 1920x1080 screen).</summary>
    [Export]
    public static int GetSystemMetrics(int index) => SystemMetric(index);

    /// <summary>Returns the desktop of a thread.</summary>
    [Export]
    public static uint GetThreadDesktop(uint threadId) => DesktopObjectHandle;

    [Export]
    public static bool GetUserObjectInformationW(uint h, int index, uint info, uint len, uint needed)
    {
        if (index == 1 && len >= 12)
        {
            M.Fill(info, 0, 12);
            M.Write32(info + 8, 1);
        } // WSF_VISIBLE

        if (needed != 0)
        {
            M.Write32(needed, 12);
        }

        return true;
    }

    /// <summary>Opens a desktop (there is only the input desktop).</summary>
    [Export]
    public static uint OpenDesktopA(uint name, uint flags, bool inherit, uint access) => DesktopObjectHandle;

    /// <summary>Opens a desktop (there is only the input desktop).</summary>
    [Export]
    public static uint OpenDesktopW(uint name, uint flags, bool inherit, uint access) => DesktopObjectHandle;

    /// <summary>Opens the desktop that receives user input.</summary>
    [Export]
    public static uint OpenInputDesktop(uint flags, bool inherit, uint access) => DesktopObjectHandle;

    /// <summary>Makes a desktop visible and active.</summary>
    [Export]
    public static bool SwitchDesktop(uint desktop) => true;

    /// <summary>Reads or changes system-wide settings (work area, non-client metrics, …).</summary>
    [Export]
    public static bool SystemParametersInfoA(uint action, uint param, uint pv, uint winIni) => SystemParametersCore(action, param, pv, false);

    /// <summary>Reads or changes system-wide settings (work area, non-client metrics, …).</summary>
    [Export]
    public static bool SystemParametersInfoW(uint action, uint param, uint pv, uint winIni) => SystemParametersCore(action, param, pv, true);
}
