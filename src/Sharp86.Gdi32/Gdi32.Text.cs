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
        int chW = dc.S.Font.CharWidth;
        int chH = dc.S.Font.PixelHeight;
        int totalW = 0;
        var widths = new int[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            widths[i] = pDx != 0 ? (int)M.Read32(pDx + ((uint)i * 4)) : (chW + dc.S.TextCharExtra);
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
            drawY -= (int)Math.Round(chH * 13.0 / 16.0);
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
                uint bk = ColorRefToBgra(dc.S.BkColor);
                var clamped = devR.Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
                for (int ry = clamped.Top; ry < clamped.Bottom; ry++)
                {
                    for (int rx = clamped.Left; rx < clamped.Right; rx++)
                    {
                        if (IsPointVisible(dc, rx, ry))
                        {
                            dc.Surface.SetPixelBgra(rx, ry, bk);
                        }
                    }
                }
            }

            if ((options & ETO_CLIPPED) != 0)
            {
                clipRect = devR;
            }
        }

        uint fg = ColorRefToBgra(dc.S.TextColor);
        uint bg = ColorRefToBgra(dc.S.BkColor);
        bool opaque = dc.S.BkMode == OPAQUE;
        bool bold = dc.S.Font.IsBold;
        bool italic = dc.S.Font.Italic != 0;

        int curX = drawX;
        for (int ci = 0; ci < text.Length; ci++)
        {
            int adv = widths[ci];
            var rows = GlyphRows(text[ci]);
            int cellW = Math.Max(chW, adv);
            for (int py = 0; py < chH; py++)
            {
                int srcY = py * 16 / chH;
                byte rowBits = rows[srcY];
                int slant = italic ? (chH - py) / 5 : 0;
                for (int px = 0; px < cellW; px++)
                {
                    int dx = curX + px + slant;
                    int dy = drawY + py;
                    if (clipRect is GdiRect cr && !cr.Contains(dx, dy))
                    {
                        continue;
                    }

                    if (!IsPointVisible(dc, dx, dy))
                    {
                        continue;
                    }

                    bool on = false;
                    if (px < chW)
                    {
                        int srcX = px * 8 / chW;
                        on = (rowBits & (0x80 >> srcX)) != 0;
                        if (!on && bold && px > 0)
                        {
                            on = (rowBits & (0x80 >> ((px - 1) * 8 / chW))) != 0;
                        }
                    }

                    if (on)
                    {
                        dc.Surface.SetPixelBgra(dx, dy, fg);
                    }
                    else if (opaque)
                    {
                        dc.Surface.SetPixelBgra(dx, dy, bg);
                    }
                }
            }

            if (dc.S.Font.Underline != 0)
            {
                int uy = drawY + Math.Min(chH - 1, (int)Math.Round(chH * 14.0 / 16.0));
                for (int px = 0; px < adv; px++)
                {
                    if ((clipRect == null || clipRect.Value.Contains(curX + px, uy)) && IsPointVisible(dc, curX + px, uy))
                    {
                        dc.Surface.SetPixelBgra(curX + px, uy, fg);
                    }
                }
            }

            if (dc.S.Font.StrikeOut != 0)
            {
                int sy = drawY + (chH / 2);
                for (int px = 0; px < adv; px++)
                {
                    if ((clipRect == null || clipRect.Value.Contains(curX + px, sy)) && IsPointVisible(dc, curX + px, sy))
                    {
                        dc.Surface.SetPixelBgra(curX + px, sy, fg);
                    }
                }
            }

            curX += adv;
        }

        if ((dc.S.TextAlign & TA_UPDATECP) != 0)
        {
            var lp = dc.DpToLp(curX, dp.Y);
            dc.S.CurX = lp.X;
            dc.S.CurY = lp.Y;
        }

        return true;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool ExtTextOutA(uint hdc, int x, int y, uint options, uint pRect, uint pStr, uint c, uint pDx)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, options, pRect, ReadText(pStr, (int)c, wide: false), pDx);
    }

    [Export]
    public static bool ExtTextOutW(uint hdc, int x, int y, uint options, uint pRect, uint pStr, uint c, uint pDx)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, options, pRect, ReadText(pStr, (int)c, wide: true), pDx);
    }

    [Export]
    public static uint GetTextAlign(uint hdc) => GetDc(hdc)?.S.TextAlign ?? HGDI_ERROR;

    [Export]
    public static int GetTextCharacterExtra(uint hdc) => GetDc(hdc)?.S.TextCharExtra ?? unchecked((int)0x80000000);

    [Export]
    public static bool PolyTextOutA(uint hdc, uint ppt, int nstrings) => PolyTextOutImpl(hdc, ppt, nstrings, wide: false);

    [Export]
    public static bool PolyTextOutW(uint hdc, uint ppt, int nstrings) => PolyTextOutImpl(hdc, ppt, nstrings, wide: true);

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

    [Export]
    public static bool TextOutA(uint hdc, int x, int y, uint pStr, int c)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, 0, 0, ReadText(pStr, c, wide: false), 0);
    }

    [Export]
    public static bool TextOutW(uint hdc, int x, int y, uint pStr, int c)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        return DrawExtTextOut(dc, x, y, 0, 0, ReadText(pStr, c, wide: true), 0);
    }
}
