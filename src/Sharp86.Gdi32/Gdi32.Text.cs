using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: text output.</content>
public static partial class Gdi32
{
    public static bool PolyTextOutImpl(uint hdc, uint ppt, int nstrings, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0 || nstrings < 0)
        {
            return false;
        }

        // POLYTEXTA/W is 40 bytes on 32-bit x86
        for (int i = 0; i < nstrings; i++)
        {
            uint p = ppt + ((uint)i * 40);
            int x = (int)M.Read32(p + 0);
            int y = (int)M.Read32(p + 4);
            uint n = M.Read32(p + 8);
            uint lpstr = M.Read32(p + 12);
            uint flags = M.Read32(p + 16);
            uint pdx = M.Read32(p + 36);
            DrawExtTextOut(dc, x, y, flags, p + 20, ReadText(lpstr, (int)n, wide), pdx);
        }

        return true;
    }

    public static string ReadText(uint ptr, int count, bool wide)
    {
        if (ptr == 0 || count == 0)
        {
            return string.Empty;
        }

        if (count < 0)
        {
            return wide ? U(ptr) : A(ptr);
        }

        if (wide)
        {
            var chars = new char[count];
            for (int i = 0; i < count; i++)
            {
                chars[i] = (char)M.Read16(ptr + ((uint)i * 2));
            }

            return new string(chars);
        }

        return Sharp86.Runtime.Emulator.Ansi.GetString(M.ReadBytes(ptr, count));
    }

    public static bool DrawExtTextOut(GdiDc dc, int x, int y, uint options, uint pRect, string text, uint pDx)
    {
        if ((dc.S.TextAlign & TA_UPDATECP) != 0)
        {
            x = dc.S.CurX;
            y = dc.S.CurY;
        }

        var dp = dc.LpToDp(x, y);
        var font = dc.S.Font;
        int chH = font.PixelHeight;
        int totalW = 0;
        var widths = new int[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            widths[i] = pDx != 0 ? (int)M.Read32(pDx + ((uint)i * 4)) : (font.GlyphOf(text[i]).Advance + dc.S.TextCharExtra);
            totalW += widths[i];
        }

        int drawX = dp.X;
        uint hAlign = dc.S.TextAlign & (TA_LEFT | TA_RIGHT | TA_CENTER);
        if (hAlign == TA_RIGHT)
        {
            drawX -= totalW;
        }
        else if (hAlign == TA_CENTER)
        {
            drawX -= totalW / 2;
        }

        int drawY = dp.Y;
        uint vAlign = dc.S.TextAlign & (TA_TOP | TA_BOTTOM | TA_BASELINE);
        if (vAlign == TA_BOTTOM)
        {
            drawY -= chH;
        }
        else if (vAlign == TA_BASELINE)
        {
            drawY -= font.Ascent;
        }

        GdiRect? clipRect = null;
        if (pRect != 0)
        {
            var r = ReadRect(pRect);
            var tl = dc.LpToDp(r.Left, r.Top);
            var br = dc.LpToDp(r.Right, r.Bottom);
            var devR = new GdiRect(tl.X, tl.Y, br.X, br.Y).Normalized();
            if ((options & ETO_OPAQUE) != 0)
            {
                FillText(devR, null);
            }

            if ((options & ETO_CLIPPED) != 0)
            {
                clipRect = devR;
            }
        }

        if (dc.S.BkMode == OPAQUE)
        {
            FillText(new(drawX, drawY, drawX + totalW, drawY + chH), clipRect);
        }

        uint fg = ColorRefToBgra(dc.S.TextColor);
        bool smooth = font.Quality != 3 && dc.Surface.BitsPerPixel > 1; // NONANTIALIASED_QUALITY
        bool slanted = font.IsSlanted;
        int underlineY = Math.Min(chH - 1, font.Ascent + 1);
        int curX = drawX;
        for (int ci = 0; ci < text.Length; ci++)
        {
            var glyph = font.GlyphOf(text[ci]);
            for (int i = 0; i < glyph.Alpha.Length; i++)
            {
                int row = glyph.Top + (i / glyph.Width);
                DrawPixel(curX + glyph.Left + (i % glyph.Width) + (slanted ? (chH - row) / 5 : 0), drawY + row, glyph.Alpha[i]);
            }

            for (int px = 0; px < widths[ci]; px++)
            {
                if (font.Underline != 0)
                {
                    DrawPixel(curX + px, drawY + underlineY, 255);
                }

                if (font.StrikeOut != 0)
                {
                    DrawPixel(curX + px, drawY + (chH / 2), 255);
                }
            }

            curX += widths[ci];
        }

        if ((dc.S.TextAlign & TA_UPDATECP) != 0)
        {
            var lp = dc.DpToLp(curX, dp.Y);
            dc.S.CurX = lp.X;
            dc.S.CurY = lp.Y;
        }

        return true;

        void FillText(GdiRect area, GdiRect? clip)
        {
            uint bg = ColorRefToBgra(dc.S.BkColor);
            area = area.Intersect(clip ?? area).Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
            for (int py = area.Top; py < area.Bottom; py++)
            {
                for (int px = area.Left; px < area.Right; px++)
                {
                    if (IsPointVisible(dc, px, py))
                    {
                        dc.Surface.SetPixelBgra(px, py, bg);
                    }
                }
            }
        }

        void DrawPixel(int px, int py, byte alpha)
        {
            if (alpha < (smooth ? 1 : 128) || clipRect?.Contains(px, py) == false || !IsPointVisible(dc, px, py))
            {
                return;
            }

            dc.Surface.SetPixelBgra(px, py, smooth && alpha < 255 ? Mix(dc.Surface.GetPixelBgra(px, py), fg, alpha) : fg);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>ExtTextOutA, ExtTextOutW: draws a text with options and character distances.</summary>
    [ExportAnsiAndWide]
    public static bool ExtTextOut(uint hdc, int x, int y, uint options, uint pRect, uint pStr, uint c, uint pDx, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, options, pRect, ReadText(pStr, (int)c, wide: wide), pDx);
    }

    [Export]
    public static uint GetTextAlign(uint hdc) => GetDc(hdc)?.S.TextAlign ?? HGDI_ERROR;

    [Export]
    public static int GetTextCharacterExtra(uint hdc) => GetDc(hdc)?.S.TextCharExtra ?? unchecked((int)0x80000000);

    /// <summary>PolyTextOutA, PolyTextOutW: draws several texts.</summary>
    [ExportAnsiAndWide]
    public static bool PolyTextOut(uint hdc, uint ppt, int nstrings, bool wide) => PolyTextOutImpl(hdc, ppt, nstrings, wide: wide);

    [Export]
    public static uint SetTextAlign(uint hdc, uint align)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return HGDI_ERROR;
        }

        uint prev = dc.S.TextAlign;
        dc.S.TextAlign = align;
        return prev;
    }

    [Export]
    public static int SetTextCharacterExtra(uint hdc, int extra)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return unchecked((int)0x80000000);
        }

        int prev = dc.S.TextCharExtra;
        dc.S.TextCharExtra = extra;
        return prev;
    }

    [Export]
    public static bool SetTextJustification(uint hdc, int extra, int count)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        dc.S.TextBreakExtra = extra;
        dc.S.TextBreakCount = count;
        return true;
    }

    /// <summary>TextOutA, TextOutW: draws a text.</summary>
    [ExportAnsiAndWide]
    public static bool TextOut(uint hdc, int x, int y, uint pStr, int c, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, 0, 0, ReadText(pStr, c, wide: wide), 0);
    }

    // ------------------------------------------------------------------ private helpers

    /// <summary>Mixes two colors; alpha 255 = only the upper one.</summary>
    private static uint Mix(uint lower, uint upper, uint alpha)
    {
        uint Channel(int shift) => (((((lower >> shift) & 0xFF) * (255 - alpha)) + (((upper >> shift) & 0xFF) * alpha) + 127) / 255) << shift;
        return 0xFF000000u | Channel(16) | Channel(8) | Channel(0);
    }
}
