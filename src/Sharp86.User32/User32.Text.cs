using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: drawing text.</content>
public static partial class User32
{
    public const uint DT_CENTER = 0x1;
    public const uint DT_RIGHT = 0x2;
    public const uint DT_VCENTER = 0x4;
    public const uint DT_BOTTOM = 0x8;
    public const uint DT_WORDBREAK = 0x10;
    public const uint DT_SINGLELINE = 0x20;
    public const uint DT_EXPANDTABS = 0x40;
    public const uint DT_NOCLIP = 0x100;
    public const uint DT_CALCRECT = 0x400;
    public const uint DT_NOPREFIX = 0x800;
    public const uint DT_HIDEPREFIX = 0x100000;

    /// <summary>DrawText: wraps, aligns and draws text in a rectangle; returns the text height.</summary>
    public static int DrawTextCore(uint hdc, string text, uint pRect, uint format)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null || pRect == 0)
        {
            return 0;
        }

        var r = Gdi32.ReadRect(pRect);
        if ((format & DT_NOPREFIX) == 0)
        {
            text = StripPrefix(text);
        }

        if ((format & DT_EXPANDTABS) != 0)
        {
            text = text.Replace("\t", "        ");
        }

        var (cw, ch) = Gdi32.MeasureText(dc, "x");
        int CharsWidth(string s) => Gdi32.MeasureText(dc, s).cx;

        var lines = new List<string>();
        if ((format & DT_SINGLELINE) != 0)
        {
            lines.Add(text.Replace("\r", string.Empty).Replace("\n", " "));
        }
        else
        {
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                if ((format & DT_WORDBREAK) == 0 || r.Width <= 0)
                {
                    lines.Add(raw);
                    continue;
                }

                string line = string.Empty;
                foreach (var word in raw.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && CharsWidth(candidate) > r.Width)
                    {
                        lines.Add(line);
                        line = word;
                    }
                    else
                    {
                        line = candidate;
                    }
                }

                lines.Add(line);
            }
        }

        int height = lines.Count * ch;
        if ((format & DT_CALCRECT) != 0)
        {
            int maxW = lines.Count == 0 ? 0 : lines.Max(CharsWidth);
            Gdi32.WriteRect(pRect, new Gdi32.GdiRect(r.Left, r.Top, r.Left + maxW, r.Top + height));
            return height;
        }

        int y = r.Top;
        if ((format & DT_SINGLELINE) != 0)
        {
            if ((format & DT_VCENTER) != 0)
            {
                y = r.Top + ((r.Height - ch) / 2);
            }
            else if ((format & DT_BOTTOM) != 0)
            {
                y = r.Bottom - ch;
            }
        }

        uint savedAlign = dc.S.TextAlign;
        dc.S.TextAlign = Gdi32.TA_LEFT | Gdi32.TA_TOP;
        foreach (var line in lines)
        {
            int w = CharsWidth(line);
            int x = (format & DT_CENTER) != 0 ? r.Left + ((r.Width - w) / 2) : (format & DT_RIGHT) != 0 ? r.Right - w : r.Left;
            Gdi32.DrawExtTextOut(dc, x, y, 0, 0, line, 0);
            y += ch;
        }

        dc.S.TextAlign = savedAlign;
        return height;
    }

    /// <summary>Removes '&amp;' mnemonic markers ("&amp;&amp;" stays a literal ampersand).</summary>
    public static string StripPrefix(string s) => s.Contains('&') ? s.Replace("&&", "\u0001").Replace("&", string.Empty).Replace("\u0001", "&") : s;

    // ------------------------------------------------------------------ exported functions

    /// <summary>Draws formatted text in a rectangle (alignment, word wrap, DT_CALCRECT).</summary>
    [Export]
    public static int DrawTextA(uint hdc, uint text, int count, uint rect, uint format) => DrawTextCore(hdc, count < 0 ? ReadText(text, false) : (false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]), rect, format);

    /// <summary>Draws formatted text in a rectangle (tab and margin parameters are ignored).</summary>
    [Export]
    public static int DrawTextExA(uint hdc, uint text, int count, uint rect, uint format, uint parms) => DrawTextCore(hdc, count < 0 ? ReadText(text, false) : (false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]), rect, format);

    /// <summary>Draws formatted text in a rectangle (tab and margin parameters are ignored).</summary>
    [Export]
    public static int DrawTextExW(uint hdc, uint text, int count, uint rect, uint format, uint parms) => DrawTextCore(hdc, count < 0 ? ReadText(text, true) : (true ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]), rect, format);

    /// <summary>Draws formatted text in a rectangle (alignment, word wrap, DT_CALCRECT).</summary>
    [Export]
    public static int DrawTextW(uint hdc, uint text, int count, uint rect, uint format) => DrawTextCore(hdc, count < 0 ? ReadText(text, true) : (true ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]), rect, format);

    /// <summary>Measures text with tab stops.</summary>
    [Export]
    public static uint GetTabbedTextExtentA(uint hdc, uint text, int count, int tabs, uint tabPositions)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        string s = (count < 0 ? ReadText(text, false) : false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]).Replace("\t", "        ");
        var (cx, cy) = Gdi32.MeasureText(dc, s);
        return (uint)(cx & 0xFFFF) | ((uint)cy << 16);
    }

    /// <summary>Measures text with tab stops.</summary>
    [Export]
    public static uint GetTabbedTextExtentW(uint hdc, uint text, int count, int tabs, uint tabPositions)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        string s = (count < 0 ? ReadText(text, true) : true ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)]).Replace("\t", "        ");
        var (cx, cy) = Gdi32.MeasureText(dc, s);
        return (uint)(cx & 0xFFFF) | ((uint)cy << 16);
    }

    /// <summary>Draws grayed (disabled) text.</summary>
    [Export]
    public static bool GrayStringA(uint hdc, uint brush, uint proc, uint data, int count, int x, int y, int cx, int cy)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (proc != 0)
        {
            return E.CallGuest(proc, hdc, data, (uint)count) != 0;
        }

        string s = count <= 0 ? A(data) : A(data)[..Math.Min(count, A(data).Length)];
        uint saved = dc.S.TextColor;
        dc.S.TextColor = SysColors[COLOR_GRAYTEXT];
        Gdi32.DrawExtTextOut(dc, x, y, 0, 0, s, 0);
        dc.S.TextColor = saved;
        return true;
    }

    /// <summary>Draws text with tab stops (tabs are expanded to 8 spaces).</summary>
    [Export]
    public static uint TabbedTextOutA(uint hdc, int x, int y, uint text, int count, int tabs, uint tabPositions, int origin)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        string s = count < 0 ? ReadText(text, false) : false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)];
        s = s.Replace("\t", "        ");
        Gdi32.DrawExtTextOut(dc, x, y, 0, 0, s, 0);
        var (cx, cy) = Gdi32.MeasureText(dc, s);
        return (uint)(cx & 0xFFFF) | ((uint)cy << 16);
    }

    /// <summary>Draws text with tab stops (tabs are expanded to 8 spaces).</summary>
    [Export]
    public static uint TabbedTextOutW(uint hdc, int x, int y, uint text, int count, int tabs, uint tabPositions, int origin)
    {
        var dc = Gdi32.GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        string s = count < 0 ? ReadText(text, true) : true ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)];
        s = s.Replace("\t", "        ");
        Gdi32.DrawExtTextOut(dc, x, y, 0, 0, s, 0);
        var (cx, cy) = Gdi32.MeasureText(dc, s);
        return (uint)(cx & 0xFFFF) | ((uint)cy << 16);
    }
}
