using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>System metrics and parameters, display information and the clipboard.</summary>
public static partial class User32Shared
{
    public const uint MonitorHandle = 0x10001;

    /// <summary>The current display mode (changed by ChangeDisplaySettings and DirectDraw's SetDisplayMode).</summary>
    public static int ScreenWidth = 1920, ScreenHeight = 1080, ScreenBpp = 32;

    /// <summary>Size of the (virtual) monitor: its native mode, the largest one offered.</summary>
    public static int DesktopWidth { get; private set; } = 1920;
    public static int DesktopHeight { get; private set; } = 1080;

    static readonly (int w, int h)[] StandardSizes = [(320, 200), (320, 240), (640, 400), (640, 480), (800, 600), (1024, 768),
        (1152, 864), (1280, 720), (1280, 800), (1280, 1024), (1366, 768), (1440, 900), (1600, 900), (1680, 1050), (1920, 1080),
        (1920, 1200), (2560, 1080), (2560, 1440), (2560, 1600), (3440, 1440), (3840, 2160)];

    /// <summary>The display modes the (virtual) monitor offers, each with 8, 16 and 32 bits per pixel.</summary>
    public static (int w, int h)[] DisplaySizes { get; private set; } = BuildSizes(1920, 1080);

    static (int w, int h)[] BuildSizes(int w, int h) =>
        StandardSizes.Where(s => s.w <= w && s.h <= h).Append((w, h)).Distinct().OrderBy(s => s.w).ThenBy(s => s.h).ToArray();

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
    public static readonly int[] DisplayDepths = [8, 16, 32];

    public static IEnumerable<(int w, int h, int bpp)> DisplayModes() =>
        from bpp in DisplayDepths from s in DisplaySizes select (s.w, s.h, bpp);

    /// <summary>
    /// Modes a program may set: the listed ones and also the standard sizes above the native size (a setting saved on
    /// a larger display keeps working; the host scales the picture anyway).
    /// </summary>
    public static bool IsSupportedMode(int w, int h, int bpp) =>
        DisplayDepths.Contains(bpp) && (DisplaySizes.Contains((w, h)) || StandardSizes.Contains((w, h)));

    /// <summary>Changes the display mode; top-level windows are told with WM_DISPLAYCHANGE.</summary>
    public static void SetScreenMode(int w, int h, int bpp)
    {
        if (w == ScreenWidth && h == ScreenHeight && bpp == ScreenBpp) return;
        ScreenWidth = w; ScreenHeight = h; ScreenBpp = bpp;
        Trace($"display mode {w}x{h}x{bpp}");
        foreach (var t in Ui.TopLevel.ToArray()) Send(t, 0x7E /* WM_DISPLAYCHANGE */, (uint)bpp, (uint)(w & 0xFFFF) | ((uint)h << 16));
    }

    /// <summary>Called before a screenshot is taken, so that e.g. DirectDraw can copy its primary surface into the window.</summary>
    public static event Action? BeforeScreenshot;
    public static void RaiseBeforeScreenshot() => BeforeScreenshot?.Invoke();

    /// <summary>GetSystemMetrics values of Windows 10 at 100 % on a 1920x1080 screen.</summary>
    public static int SystemMetric(int index) => index switch
    {
        0 => ScreenWidth, 1 => ScreenHeight,  // SM_CXSCREEN, SM_CYSCREEN
        2 => 17, 3 => 17,                     // SM_CXVSCROLL, SM_CYHSCROLL
        4 => 23,                              // SM_CYCAPTION
        5 => 1, 6 => 1,                       // SM_CXBORDER, SM_CYBORDER
        7 => 3, 8 => 3,                       // SM_CXDLGFRAME, SM_CYDLGFRAME
        9 => 17, 10 => 17,                    // SM_CYVTHUMB, SM_CXHTHUMB
        11 => 32, 12 => 32,                   // SM_CXICON, SM_CYICON
        13 => 32, 14 => 32,                   // SM_CXCURSOR, SM_CYCURSOR
        15 => 20,                             // SM_CYMENU
        16 => ScreenWidth, 17 => ScreenHeight - 63, // SM_CXFULLSCREEN, SM_CYFULLSCREEN
        19 => 1,                              // SM_MOUSEPRESENT
        20 => 17, 21 => 17,                   // SM_CYVSCROLL, SM_CXHSCROLL
        28 => 136, 29 => 39,                  // SM_CXMIN, SM_CYMIN
        30 => 36, 31 => 22,                   // SM_CXSIZE, SM_CYSIZE
        32 => 4, 33 => 4,                     // SM_CXFRAME, SM_CYFRAME
        34 => 136, 35 => 39,                  // SM_CXMINTRACK, SM_CYMINTRACK
        36 => 4, 37 => 4,                     // SM_CXDOUBLECLK, SM_CYDOUBLECLK
        38 => 75, 39 => 75,                   // SM_CXICONSPACING, SM_CYICONSPACING
        43 => 3,                              // SM_CMOUSEBUTTONS
        45 => 2, 46 => 2,                     // SM_CXEDGE, SM_CYEDGE
        49 => 16, 50 => 16,                   // SM_CXSMICON, SM_CYSMICON
        51 => 23,                             // SM_CYSMCAPTION
        52 => 22, 53 => 22,                   // SM_CXSMSIZE, SM_CYSMSIZE
        54 => 19, 55 => 19,                   // SM_CXMENUSIZE, SM_CYMENUSIZE
        59 => 1936, 60 => 1096,               // SM_CXMAXTRACK, SM_CYMAXTRACK
        61 => 1936, 62 => 1056,               // SM_CXMAXIMIZED, SM_CYMAXIMIZED
        63 => 1,                              // SM_NETWORK
        67 => 0,                              // SM_CLEANBOOT
        68 => 4, 69 => 4,                     // SM_CXDRAG, SM_CYDRAG
        71 => 13, 72 => 13,                   // SM_CXMENUCHECK, SM_CYMENUCHECK
        75 => 1,                              // SM_MOUSEWHEELPRESENT
        76 => 0, 77 => 0,                     // SM_XVIRTUALSCREEN, SM_YVIRTUALSCREEN
        78 => ScreenWidth, 79 => ScreenHeight, // SM_CXVIRTUALSCREEN, SM_CYVIRTUALSCREEN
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
                G.WriteRect(pv, new(0, 0, 1920, 1040));
                return true;
            case 0x29: // SPI_GETNONCLIENTMETRICS
            {
                uint lf = wide ? 92u : 60u;
                var font = (G.GdiFont)E.Handles.Get(G.State.Stock[G.DEFAULT_GUI_FONT])!;
                uint size = M.Read32(pv);
                M.Fill(pv + 4, 0, Math.Max(size, 4) - 4);
                uint p = pv + 4;
                foreach (var v in new uint[] { 1, 17, 17, 22, 22 }) { M.Write32(p, v); p += 4; }
                G.WriteLogFont(font, p, wide); p += lf;                         // lfCaptionFont
                M.Write32(p, 22); M.Write32(p + 4, 22); p += 8;
                G.WriteLogFont(font, p, wide); p += lf;                         // lfSmCaptionFont
                M.Write32(p, 19); M.Write32(p + 4, 19); p += 8;
                G.WriteLogFont(font, p, wide); p += lf;                         // lfMenuFont
                G.WriteLogFont(font, p, wide); p += lf;                         // lfStatusFont
                G.WriteLogFont(font, p, wide); p += lf;                         // lfMessageFont
                if (size >= p - pv + 4) M.Write32(p, 4);                         // iPaddedBorderWidth
                return true;
            }
            case 0x1F: // SPI_GETICONTITLELOGFONT
                G.WriteLogFont((G.GdiFont)E.Handles.Get(G.State.Stock[G.DEFAULT_GUI_FONT])!, pv, wide);
                return true;
            case 0x0D: if (pv != 0) M.Write32(pv, 75); return true;           // SPI_ICONHORIZONTALSPACING
            case 0x0E: if (pv != 0) M.Write32(pv, 1000); return true;         // SPI_GETSCREENSAVETIMEOUT
            case 0x16: if (pv != 0) M.Write32(pv, 1); return true;            // SPI_GETKEYBOARDDELAY
            case 0x0A: if (pv != 0) M.Write32(pv, 31); return true;           // SPI_GETKEYBOARDSPEED
            case 0x68: if (pv != 0) M.Write32(pv, 3); return true;            // SPI_GETWHEELSCROLLLINES
            case 0x70: if (pv != 0) M.Write32(pv, 10); return true;           // SPI_GETMOUSESPEED
            case 0x1024: if (pv != 0) M.Write32(pv, 1); return true;          // SPI_GETDROPSHADOW
            case 0x100A or 0x1018 or 0x1042: if (pv != 0) M.Write32(pv, 1); return true; // animations, gradient captions
            case 0x4A: if (pv != 0) M.Write32(pv, 0); return true;            // SPI_GETFONTSMOOTHING (FALSE: bitmap font)
            case 0x2C: // SPI_GETICONMETRICS
            {
                uint size = M.Read32(pv);
                M.Fill(pv + 4, 0, Math.Max(size, 4) - 4);
                M.Write32(pv + 4, 75); M.Write32(pv + 8, 75); M.Write32(pv + 12, 1);
                G.WriteLogFont((G.GdiFont)E.Handles.Get(G.State.Stock[G.DEFAULT_GUI_FONT])!, pv + 16, wide);
                return true;
            }
            default:
                // other SPI_GET* actions store a BOOL/UINT; SPI_SET* actions are accepted
                bool isGet = action < 0x2000 && (action & 1) == 0 || action is >= 0x1000 and < 0x2000 && (action & 1) == 0;
                if (isGet && pv != 0 && param <= 4) M.Write32(pv, 0);
                return true;
        }
    }

    /// <summary>Fills a DEVMODE with a display mode (default: the current one), 60 Hz.</summary>
    public static void WriteDevMode(uint dm, bool wide) => WriteDevMode(dm, wide, ScreenWidth, ScreenHeight, ScreenBpp);

    public static void WriteDevMode(uint dm, bool wide, int width, int height, int bpp)
    {
        uint name = wide ? 64u : 32u;
        ushort size = M.Read16(dm + name + 4);
        if (size == 0) size = (ushort)(wide ? 220 : 156);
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

    /// <summary>The clipboard of the process: format → global memory handle.</summary>
    public static Dictionary<uint, uint> Clipboard
    {
        get
        {
            if (!E.State.TryGetValue("user32.clipboard", out var c)) E.State["user32.clipboard"] = c = new Dictionary<uint, uint>();
            return (Dictionary<uint, uint>)c;
        }
    }

    public static uint RegisteredClipboardFormat(string name)
    {
        var ui = Ui;
        if (!ui.RegisteredMessages.TryGetValue("clipboard:" + name, out uint id)) ui.RegisteredMessages["clipboard:" + name] = id = ui.NextMessage++;
        return id;
    }

    public const uint DesktopObjectHandle = 0x10020;

    /// <summary>VkKeyScan for the US keyboard layout: low byte virtual-key code, high byte shift state (1 = Shift).</summary>
    public static uint VkKeyScanCore(char c)
    {
        if (c is >= 'a' and <= 'z') return (uint)char.ToUpperInvariant(c);
        if (c is >= 'A' and <= 'Z') return 0x100u | c;
        if (c is >= '0' and <= '9') return c;
        const string shiftedDigits = ")!@#$%^&*(";
        int d = shiftedDigits.IndexOf(c);
        if (d >= 0) return 0x100u | (uint)('0' + d);
        return c switch
        {
            ' ' => 0x20, '\r' => 0x0D, '\n' => 0x20D, '\t' => 0x09, '\b' => 0x08, '\x1B' => 0x1B,
            ';' => 0xBA, ':' => 0x1BA, '=' => 0xBB, '+' => 0x1BB, ',' => 0xBC, '<' => 0x1BC,
            '-' => 0xBD, '_' => 0x1BD, '.' => 0xBE, '>' => 0x1BE, '/' => 0xBF, '?' => 0x1BF,
            '`' => 0xC0, '~' => 0x1C0, '[' => 0xDB, '{' => 0x1DB, '\\' => 0xDC, '|' => 0x1DC,
            ']' => 0xDD, '}' => 0x1DD, '\'' => 0xDE, '"' => 0x1DE,
            _ => 0xFFFF,
        };
    }
}
