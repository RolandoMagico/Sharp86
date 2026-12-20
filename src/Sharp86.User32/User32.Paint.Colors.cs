using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: system colours, fills and edges.</content>
public static partial class User32
{
    public const int COLOR_WINDOW = 5;
    public const int COLOR_WINDOWTEXT = 8;
    public const int COLOR_BTNFACE = 15;
    public const int COLOR_BTNSHADOW = 16;
    public const int COLOR_GRAYTEXT = 17;
    public const int COLOR_BTNTEXT = 18;
    public const int COLOR_BTNHIGHLIGHT = 20;
    public const int COLOR_3DDKSHADOW = 21;
    public const int COLOR_HIGHLIGHT = 13;
    public const int COLOR_HIGHLIGHTTEXT = 14;
    public const int COLOR_ACTIVECAPTION = 2;
    public const int COLOR_CAPTIONTEXT = 9;
    public const int COLOR_ACTIVEBORDER = 10;
    public const int COLOR_MENU = 4;

    /// <summary>Windows 10 default system colours as COLORREF (0x00BBGGRR).</summary>
    public static readonly uint[] SysColors = InitSysColors();

    private static uint[]? sysBrushes;

    /// <summary>The stock brush of a system colour (GetSysColorBrush).</summary>
    public static uint SysColorBrush(int index)
    {
        if ((uint)index >= SysColors.Length)
        {
            return 0;
        }

        sysBrushes ??= new uint[SysColors.Length];
        if (sysBrushes[index] == 0 || E.Handles.Get(sysBrushes[index]) is not Gdi32.GdiBrush)
        {
            var b = new Gdi32.GdiBrush { Style = Gdi32.BS_SOLID, Color = SysColors[index], IsStock = true };
            b.Handle = E.Handles.Add(b);
            sysBrushes[index] = b.Handle;
        }

        return sysBrushes[index];
    }

    /// <summary>Accepts a brush handle or a system colour index + 1 (as in WNDCLASS.hbrBackground).</summary>
    public static Gdi32.GdiBrush? ResolveBrush(uint hbr)
    {
        if (hbr != 0 && hbr <= (uint)SysColors.Length)
        {
            hbr = SysColorBrush((int)hbr - 1);
        }

        return E.Handles.Get(hbr) as Gdi32.GdiBrush;
    }

    /// <summary>FillRect: fills a logical rectangle with a brush, ignoring ROP2 and the DC's own brush.</summary>
    public static bool FillRectCore(uint hdc, Gdi32.GdiRect r, uint hbr)
    {
        var dc = Gdi32.GetDc(hdc);
        var brush = ResolveBrush(hbr);
        if (dc == null || brush == null)
        {
            return false;
        }

        var savedBrush = dc.S.Brush;
        int savedRop = dc.S.Rop2;
        dc.S.Brush = brush;
        dc.S.Rop2 = Gdi32.R2_COPYPEN;
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right, r.Bottom);
        Gdi32.FillRectDevice(dc, new Gdi32.GdiRect(a.X, a.Y, b.X, b.Y));
        dc.S.Brush = savedBrush;
        dc.S.Rop2 = savedRop;
        return true;
    }

    public static void FillColor(uint hdc, Gdi32.GdiRect r, int sysColor) => FillRectCore(hdc, r, SysColorBrush(sysColor));

    /// <summary>Draws a 1-pixel frame with two colours (top/left and bottom/right).</summary>
    public static void Frame3D(uint hdc, Gdi32.GdiRect r, int topLeft, int bottomRight)
    {
        FillColor(hdc, new(r.Left, r.Top, r.Right, r.Top + 1), topLeft);
        FillColor(hdc, new(r.Left, r.Top, r.Left + 1, r.Bottom), topLeft);
        FillColor(hdc, new(r.Left, r.Bottom - 1, r.Right, r.Bottom), bottomRight);
        FillColor(hdc, new(r.Right - 1, r.Top, r.Right, r.Bottom), bottomRight);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Draws a 3D edge (raised or sunken).</summary>
    [Export]
    public static bool DrawEdge(uint hdc, uint rect, uint edge, uint flags)
    {
        var r = Gdi32.ReadRect(rect);
        bool raised = (edge & 0x5) != 0; // BDR_RAISEDOUTER | BDR_RAISEDINNER
        Frame3D(hdc, r, raised ? COLOR_BTNHIGHLIGHT : COLOR_BTNSHADOW, raised ? COLOR_3DDKSHADOW : COLOR_BTNHIGHLIGHT);
        if ((edge & 0xC) != 0 && (edge & 0x3) != 0)
        {
            Frame3D(hdc, new(r.Left + 1, r.Top + 1, r.Right - 1, r.Bottom - 1), raised ? COLOR_BTNFACE : COLOR_3DDKSHADOW, raised ? COLOR_BTNSHADOW : COLOR_BTNFACE);
        }

        if ((flags & 0x800) != 0)
        {
            FillColor(hdc, new(r.Left + 2, r.Top + 2, r.Right - 2, r.Bottom - 2), COLOR_BTNFACE); // BF_MIDDLE
        }

        if ((flags & 0x2000) != 0)
        {
            Gdi32.WriteRect(rect, new(r.Left + 2, r.Top + 2, r.Right - 2, r.Bottom - 2));       // BF_ADJUST
        }

        return true;
    }

    /// <summary>Draws a dotted focus rectangle (XOR).</summary>
    [Export]
    public static bool DrawFocusRect(uint hdc, uint rect)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var r = Gdi32.ReadRect(rect);
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right - 1, r.Bottom - 1);
        void Xor(int x, int y)
        {
            if ((x + y) % 2 == 0)
            {
                dc.Surface.SetPixelBgra(x, y, dc.Surface.GetPixelBgra(x, y) ^ 0x00FFFFFFu);
            }
        }

        for (int x = a.X; x <= b.X; x++)
        {
            Xor(x, a.Y);
            if (b.Y != a.Y)
            {
                Xor(x, b.Y);
            }
        }

        for (int y = a.Y + 1; y < b.Y; y++)
        {
            Xor(a.X, y);
            if (b.X != a.X)
            {
                Xor(b.X, y);
            }
        }

        return true;
    }

    /// <summary>Fills a rectangle with a brush (or a system colour index + 1).</summary>
    [Export]
    public static int FillRect(uint hdc, uint rect, uint brush) => FillRectCore(hdc, Gdi32.ReadRect(rect), brush) ? 1 : 0;

    /// <summary>Draws a one-pixel frame with a brush.</summary>
    [Export]
    public static int FrameRect(uint hdc, uint rect, uint brush)
    {
        var r = Gdi32.ReadRect(rect);
        if (r.IsEmpty)
        {
            return 1;
        }

        FillRectCore(hdc, new(r.Left, r.Top, r.Right, r.Top + 1), brush);
        FillRectCore(hdc, new(r.Left, r.Bottom - 1, r.Right, r.Bottom), brush);
        FillRectCore(hdc, new(r.Left, r.Top, r.Left + 1, r.Bottom), brush);
        FillRectCore(hdc, new(r.Right - 1, r.Top, r.Right, r.Bottom), brush);
        return 1;
    }

    /// <summary>Returns a system colour (Windows 10 defaults).</summary>
    [Export]
    public static uint GetSysColor(int index) => (uint)index < (uint)SysColors.Length ? SysColors[index] : 0;

    /// <summary>Returns the stock brush of a system colour.</summary>
    [Export]
    public static uint GetSysColorBrush(int index) => SysColorBrush(index);

    /// <summary>Inverts the colours in a rectangle.</summary>
    [Export]
    public static bool InvertRect(uint hdc, uint rect)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var r = Gdi32.ReadRect(rect);
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right, r.Bottom);
        for (int y = Math.Max(0, a.Y); y < Math.Min(dc.Surface.Height, b.Y); y++)
        {
            for (int x = Math.Max(0, a.X); x < Math.Min(dc.Surface.Width, b.X); x++)
            {
                dc.Surface.SetPixelBgra(x, y, dc.Surface.GetPixelBgra(x, y) ^ 0x00FFFFFFu);
            }
        }

        return true;
    }

    /// <summary>Changes system colours (for this process).</summary>
    [Export]
    public static bool SetSysColors(int count, uint indexes, uint colors)
    {
        for (int i = 0; i < count; i++)
        {
            int idx = (int)M.Read32(indexes + ((uint)i * 4));
            if ((uint)idx < (uint)SysColors.Length)
            {
                SysColors[idx] = M.Read32(colors + ((uint)i * 4));
            }
        }

        return true;
    }

    // ------------------------------------------------------------------ private helpers

    private static uint[] InitSysColors()
    {
        uint[] rgb =
        [
            0xC8C8C8, 0x000000, 0x99B4D1, 0xBFCDDB, 0xF0F0F0, 0xFFFFFF, 0x646464, 0x000000, 0x000000, 0x000000,
            0xB4B4B4, 0xF4F7FC, 0xABABAB, 0x0078D7, 0xFFFFFF, 0xF0F0F0, 0xA0A0A0, 0x6D6D6D, 0x000000, 0x000000,
            0xFFFFFF, 0x696969, 0xE3E3E3, 0x000000, 0xFFFFE1, 0x000000, 0x0066CC, 0xB9D1EA, 0xD7E4F2, 0x3399FF, 0xF0F0F0,
        ];
        return rgb.Select(c => ((c & 0xFF) << 16) | (c & 0xFF00) | ((c >> 16) & 0xFF)).ToArray();
    }
}
