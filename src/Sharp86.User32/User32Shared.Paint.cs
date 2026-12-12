using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>System colours, drawing helpers (FillRect, DrawText, 3D frames), DefWindowProc and screenshots.</summary>
public static partial class User32Shared
{
    public const int COLOR_WINDOW = 5, COLOR_WINDOWTEXT = 8, COLOR_BTNFACE = 15, COLOR_BTNSHADOW = 16,
        COLOR_GRAYTEXT = 17, COLOR_BTNTEXT = 18, COLOR_BTNHIGHLIGHT = 20, COLOR_3DDKSHADOW = 21, COLOR_HIGHLIGHT = 13,
        COLOR_HIGHLIGHTTEXT = 14, COLOR_ACTIVECAPTION = 2, COLOR_CAPTIONTEXT = 9, COLOR_ACTIVEBORDER = 10, COLOR_MENU = 4;

    /// <summary>Windows 10 default system colours as COLORREF (0x00BBGGRR).</summary>
    public static readonly uint[] SysColors = InitSysColors();

    static uint[] InitSysColors()
    {
        uint[] rgb =
        [
            0xC8C8C8, 0x000000, 0x99B4D1, 0xBFCDDB, 0xF0F0F0, 0xFFFFFF, 0x646464, 0x000000, 0x000000, 0x000000,
            0xB4B4B4, 0xF4F7FC, 0xABABAB, 0x0078D7, 0xFFFFFF, 0xF0F0F0, 0xA0A0A0, 0x6D6D6D, 0x000000, 0x000000,
            0xFFFFFF, 0x696969, 0xE3E3E3, 0x000000, 0xFFFFE1, 0x000000, 0x0066CC, 0xB9D1EA, 0xD7E4F2, 0x3399FF, 0xF0F0F0,
        ];
        return rgb.Select(c => ((c & 0xFF) << 16) | (c & 0xFF00) | ((c >> 16) & 0xFF)).ToArray();
    }

    static uint[]? _sysBrushes;

    /// <summary>The stock brush of a system colour (GetSysColorBrush).</summary>
    public static uint SysColorBrush(int index)
    {
        if ((uint)index >= SysColors.Length) return 0;
        _sysBrushes ??= new uint[SysColors.Length];
        if (_sysBrushes[index] == 0 || E.Handles.Get(_sysBrushes[index]) is not G.GdiBrush)
        {
            var b = new G.GdiBrush { Style = G.BS_SOLID, Color = SysColors[index], IsStock = true };
            b.Handle = E.Handles.Add(b);
            _sysBrushes[index] = b.Handle;
        }
        return _sysBrushes[index];
    }

    /// <summary>Accepts a brush handle or a system colour index + 1 (as in WNDCLASS.hbrBackground).</summary>
    public static G.GdiBrush? ResolveBrush(uint hbr)
    {
        if (hbr != 0 && hbr <= (uint)SysColors.Length) hbr = SysColorBrush((int)hbr - 1);
        return E.Handles.Get(hbr) as G.GdiBrush;
    }

    /// <summary>FillRect: fills a logical rectangle with a brush, ignoring ROP2 and the DC's own brush.</summary>
    public static bool FillRectCore(uint hdc, G.GdiRect r, uint hbr)
    {
        var dc = G.GetDc(hdc);
        var brush = ResolveBrush(hbr);
        if (dc == null || brush == null) return false;
        var savedBrush = dc.S.Brush;
        int savedRop = dc.S.Rop2;
        dc.S.Brush = brush;
        dc.S.Rop2 = G.R2_COPYPEN;
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right, r.Bottom);
        G.FillRectDevice(dc, new G.GdiRect(a.X, a.Y, b.X, b.Y));
        dc.S.Brush = savedBrush;
        dc.S.Rop2 = savedRop;
        return true;
    }

    public static void FillColor(uint hdc, G.GdiRect r, int sysColor) => FillRectCore(hdc, r, SysColorBrush(sysColor));

    /// <summary>Draws a 1-pixel frame with two colours (top/left and bottom/right).</summary>
    public static void Frame3D(uint hdc, G.GdiRect r, int topLeft, int bottomRight)
    {
        FillColor(hdc, new(r.Left, r.Top, r.Right, r.Top + 1), topLeft);
        FillColor(hdc, new(r.Left, r.Top, r.Left + 1, r.Bottom), topLeft);
        FillColor(hdc, new(r.Left, r.Bottom - 1, r.Right, r.Bottom), bottomRight);
        FillColor(hdc, new(r.Right - 1, r.Top, r.Right, r.Bottom), bottomRight);
    }

    public const uint DT_CENTER = 0x1, DT_RIGHT = 0x2, DT_VCENTER = 0x4, DT_BOTTOM = 0x8, DT_WORDBREAK = 0x10,
        DT_SINGLELINE = 0x20, DT_EXPANDTABS = 0x40, DT_NOCLIP = 0x100, DT_CALCRECT = 0x400, DT_NOPREFIX = 0x800,
        DT_HIDEPREFIX = 0x100000;

    /// <summary>DrawText: wraps, aligns and draws text in a rectangle; returns the text height.</summary>
    public static int DrawTextCore(uint hdc, string text, uint pRect, uint format)
    {
        var dc = G.GetDc(hdc);
        if (dc == null || pRect == 0) return 0;
        var r = G.ReadRect(pRect);
        if ((format & DT_NOPREFIX) == 0) text = StripPrefix(text);
        if ((format & DT_EXPANDTABS) != 0) text = text.Replace("\t", "        ");
        var (cw, ch) = G.MeasureText(dc, "x");
        int CharsWidth(string s) => G.MeasureText(dc, s).cx;

        var lines = new List<string>();
        if ((format & DT_SINGLELINE) != 0) lines.Add(text.Replace("\r", "").Replace("\n", " "));
        else
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                if ((format & DT_WORDBREAK) == 0 || r.Width <= 0) { lines.Add(raw); continue; }
                string line = "";
                foreach (var word in raw.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && CharsWidth(candidate) > r.Width) { lines.Add(line); line = word; }
                    else line = candidate;
                }
                lines.Add(line);
            }

        int height = lines.Count * ch;
        if ((format & DT_CALCRECT) != 0)
        {
            int maxW = lines.Count == 0 ? 0 : lines.Max(CharsWidth);
            G.WriteRect(pRect, new G.GdiRect(r.Left, r.Top, r.Left + maxW, r.Top + height));
            return height;
        }
        int y = r.Top;
        if ((format & DT_SINGLELINE) != 0)
        {
            if ((format & DT_VCENTER) != 0) y = r.Top + (r.Height - ch) / 2;
            else if ((format & DT_BOTTOM) != 0) y = r.Bottom - ch;
        }
        uint savedAlign = dc.S.TextAlign;
        dc.S.TextAlign = G.TA_LEFT | G.TA_TOP;
        foreach (var line in lines)
        {
            int w = CharsWidth(line);
            int x = (format & DT_CENTER) != 0 ? r.Left + (r.Width - w) / 2 : (format & DT_RIGHT) != 0 ? r.Right - w : r.Left;
            G.DrawExtTextOut(dc, x, y, 0, 0, line, 0);
            y += ch;
        }
        dc.S.TextAlign = savedAlign;
        return height;
    }

    /// <summary>Removes '&amp;' mnemonic markers ("&amp;&amp;" stays a literal ampersand).</summary>
    public static string StripPrefix(string s) => s.Contains('&') ? s.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&") : s;

    // ------------------------------------------------------------------ DefWindowProc

    public const uint SC_CLOSE = 0xF060, HTCLIENT = 1, HTTRANSPARENT = 0xFFFFFFFF, MA_ACTIVATE = 1;

    public static uint DefWindowProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        switch (msg)
        {
            case WM_NCCREATE:
            {
                uint name = M.Read32(lp + 36);
                if (name != 0 && (name >> 16) != 0) w.Text = ReadText(name, wide);
                return 1;
            }
            case WM_CLOSE:
                DestroyWindowCore(w);
                return 0;
            case WM_SETTEXT:
                w.Text = ReadText(lp, wide);
                if (!w.IsChildWindow) Trace($"window 0x{w.Handle:X} title: \"{w.Text}\"");
                Invalidate(w, null, true);
                return 1;
            case WM_GETTEXT:
                return (uint)WriteText(lp, w.Text, wp, wide);
            case WM_GETTEXTLENGTH:
                return (uint)w.Text.Length;
            case WM_ERASEBKGND:
            {
                uint brush = w.Class.Background;
                if (brush == 0) return 0;
                FillRectCore(wp, ClientRect(w), brush);
                return 1;
            }
            case WM_PAINT:
            {
                uint ps = E.ProcessHeap.Alloc(64, true);
                BeginPaintCore(w, ps);
                ReleaseDcCore(M.Read32(ps));
                E.ProcessHeap.Free(ps);
                return 0;
            }
            case WM_WINDOWPOSCHANGED:
            {
                uint flags = M.Read32(lp + 24);
                if ((flags & SWP_NOMOVE) == 0) Send(w, WM_MOVE, 0, MoveParam(w));
                if ((flags & SWP_NOSIZE) == 0)
                {
                    uint type = (w.Style & WS_MAXIMIZE) != 0 ? 2u : (w.Style & WS_MINIMIZE) != 0 ? 1u : 0u;
                    Send(w, WM_SIZE, type, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
                }
                return 0;
            }
            case WM_SYSCOMMAND:
                if ((wp & 0xFFF0) == SC_CLOSE) Send(w, WM_CLOSE, 0, 0);
                return 0;
            case WM_SYSKEYDOWN:
                if (wp == VK_F4 && !w.IsChildWindow) Send(w, WM_SYSCOMMAND, SC_CLOSE, 0); // Alt+F4
                return 0;
            case WM_ACTIVATE:
                if ((wp & 0xFFFF) != 0 && !w.IsChildWindow) SetFocusCore(hwnd);
                return 0;
            case WM_NCHITTEST: return HTCLIENT;
            case WM_MOUSEACTIVATE: return MA_ACTIVATE;
            case WM_NCACTIVATE: return 1;
            case WM_QUERYENDSESSION or WM_QUERYOPEN: return 1;
            case WM_SETFONT:
                w.Font = wp;
                if (lp != 0) Invalidate(w, null, true);
                return 0;
            case WM_GETFONT: return w.Font;
            case WM_SETICON:
            {
                uint old = wp == 0 ? w.IconSm : w.Icon;
                if (wp == 0) w.IconSm = lp; else w.Icon = lp;
                return old;
            }
            case WM_GETICON: return wp == 0 ? w.IconSm : w.Icon;
            case WM_NOTIFYFORMAT: return wide ? 2u : 1u;
            case >= WM_CTLCOLORMSGBOX and <= WM_CTLCOLORSTATIC:
            {
                var dc = G.GetDc(wp);
                bool white = msg is WM_CTLCOLOREDIT or WM_CTLCOLORLISTBOX;
                if (dc != null)
                {
                    dc.S.TextColor = SysColors[COLOR_WINDOWTEXT];
                    dc.S.BkColor = SysColors[white ? COLOR_WINDOW : COLOR_BTNFACE];
                }
                return SysColorBrush(white ? COLOR_WINDOW : COLOR_BTNFACE);
            }
            default:
                return 0;
        }
    }

    // ------------------------------------------------------------------ screenshots

    /// <summary>Saves the main window (frame, caption, menu bar, client area, child windows) as a BMP file.</summary>
    public static void TakeScreenshot()
    {
        var ui = Ui;
        string? path = E.Options.ScreenshotPath;
        if (path == null || ui.ScreenshotTaken) return;
        var main = MainWindow();
        if (main == null) return;
        ui.ScreenshotTaken = true;
        foreach (var w in Tree(main).Where(w => w.NeedsPaint && ReallyVisible(w)).ToArray()) Send(w, WM_PAINT, 0, 0);
        try
        {
            var frame = ComposeScreen();
            if (frame == null) return;
            WriteBmp(path, frame.Value.frame);
            E.Log($"sharp86: screenshot of \"{main.Text}\" saved to {path}");
        }
        catch (Exception ex) { E.Log($"sharp86: screenshot failed: {ex.Message}"); }
    }

    static void WriteBmp(string path, G.GdiBitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height, size = w * h * 4;
        using var fs = File.Create(path);
        using var bw = new BinaryWriter(fs);
        bw.Write((ushort)0x4D42); bw.Write(54 + size); bw.Write(0); bw.Write(54);
        bw.Write(40); bw.Write(w); bw.Write(-h); bw.Write((ushort)1); bw.Write((ushort)32);
        bw.Write(0); bw.Write(size); bw.Write(2835); bw.Write(2835); bw.Write(0); bw.Write(0);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) bw.Write(bmp.GetPixelBgra(x, y));
    }
}
