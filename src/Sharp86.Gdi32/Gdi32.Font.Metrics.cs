using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: text and character metrics.</content>
public static partial class Gdi32
{
    public static uint GetOtmImpl(uint hdc, uint cbData, uint potm, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        uint need = wide ? 212u : 208u;
        if (potm == 0)
        {
            return need;
        }

        if (cbData < need)
        {
            return 0;
        }

        M.Fill(potm, 0, need);
        M.Write32(potm + 0, need);
        WriteTextMetrics(dc, potm + 4, wide);
        return need;
    }

    public static bool GetExImpl(uint hdc, uint pStr, int cchString, int nMaxExtent, uint lpnFit, uint alpDx, uint psz, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0)
        {
            return false;
        }

        string s = ReadText(pStr, cchString, wide);
        int adv = Math.Max(1, dc.S.Font.CharWidth + dc.S.TextCharExtra);
        int fit = 0;
        for (int i = 0; i < s.Length; i++)
        {
            int cur = (i + 1) * adv;
            if (alpDx != 0)
            {
                M.Write32(alpDx + ((uint)i * 4), (uint)cur);
            }

            if (lpnFit != 0 && cur <= nMaxExtent)
            {
                fit = i + 1;
            }
        }

        if (lpnFit != 0)
        {
            M.Write32(lpnFit, (uint)fit);
        }

        WriteSize(psz, s.Length * adv, dc.S.Font.PixelHeight);
        return true;
    }

    public static (int Cx, int Cy) MeasureText(GdiDc dc, string text)
    {
        int chW = dc.S.Font.CharWidth;
        int chH = dc.S.Font.PixelHeight;
        int cx = text.Length == 0 ? 0 : text.Length * (chW + dc.S.TextCharExtra);
        return (Math.Max(0, cx), chH);
    }

    public static void WriteTextMetrics(GdiDc dc, uint ptm, bool wide)
    {
        var f = dc.S.Font;
        int h = f.PixelHeight;
        int ascent = Math.Max(1, (int)Math.Round(h * 13.0 / 16.0));
        int descent = Math.Max(1, h - ascent);
        int aveW = f.CharWidth;
        int maxW = aveW + (f.IsBold ? 1 : 0);

        M.Write32(ptm + 0, (uint)h);
        M.Write32(ptm + 4, (uint)ascent);
        M.Write32(ptm + 8, (uint)descent);
        M.Write32(ptm + 12, (uint)Math.Max(1, h / 8));  // tmInternalLeading
        M.Write32(ptm + 16, 0);                          // tmExternalLeading
        M.Write32(ptm + 20, (uint)aveW);
        M.Write32(ptm + 24, (uint)maxW);
        M.Write32(ptm + 28, (uint)f.Weight);
        M.Write32(ptm + 32, (uint)(f.Italic != 0 ? Math.Max(1, h / 5) : 0)); // tmOverhang
        M.Write32(ptm + 36, 96);
        M.Write32(ptm + 40, 96);
        if (wide)
        {
            M.Write16(ptm + 44, 0x20);
            M.Write16(ptm + 46, 0xFF);
            M.Write16(ptm + 48, '?');
            M.Write16(ptm + 50, ' ');
            M.Write8(ptm + 52, f.Italic);
            M.Write8(ptm + 53, f.Underline);
            M.Write8(ptm + 54, f.StrikeOut);
            M.Write8(ptm + 55, (byte)((f.PitchAndFamily & 0xF0) | 0x06)); // TMPF_VECTOR | TMPF_TRUETYPE
            M.Write8(ptm + 56, f.CharSet);
        }
        else
        {
            M.Write8(ptm + 44, 0x20);
            M.Write8(ptm + 45, 0xFF);
            M.Write8(ptm + 46, (byte)'?');
            M.Write8(ptm + 47, (byte)' ');
            M.Write8(ptm + 48, f.Italic);
            M.Write8(ptm + 49, f.Underline);
            M.Write8(ptm + 50, f.StrikeOut);
            M.Write8(ptm + 51, (byte)((f.PitchAndFamily & 0xF0) | 0x06));
            M.Write8(ptm + 52, f.CharSet);
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool GetAspectRatioFilterEx(uint hdc, uint psz)
    {
        if (GetDc(hdc) == null || psz == 0)
        {
            return false;
        }

        WriteSize(psz, 1, 1);
        return true;
    }

    /// <summary>GetCharABCWidthsA, GetCharABCWidthsW: returns the A, B and C widths of characters.</summary>
    [ExportAnsiAndWide]
    public static bool GetCharABCWidths(uint hdc, uint first, uint last, uint pAbc)
    {
        var dc = GetDc(hdc);
        if (dc == null || pAbc == 0 || last < first)
        {
            return false;
        }

        uint b = (uint)Math.Max(1, dc.S.Font.CharWidth - 1);
        for (uint i = 0; i <= last - first; i++)
        {
            uint p = pAbc + (i * 12);
            M.Write32(p + 0, 0);
            M.Write32(p + 4, b);
            M.Write32(p + 8, 1);
        }

        return true;
    }

    /// <summary>GetCharABCWidthsFloatA, GetCharABCWidthsFloatW: returns the A, B and C widths of characters as floats.</summary>
    [ExportAnsiAndWide]
    public static bool GetCharABCWidthsFloat(uint hdc, uint first, uint last, uint pAbcf)
    {
        var dc = GetDc(hdc);
        if (dc == null || pAbcf == 0 || last < first)
        {
            return false;
        }

        uint bBits = BitConverter.SingleToUInt32Bits(Math.Max(1f, dc.S.Font.CharWidth - 1));
        uint cBits = BitConverter.SingleToUInt32Bits(1f);
        for (uint i = 0; i <= last - first; i++)
        {
            uint p = pAbcf + (i * 12);
            M.Write32(p + 0, 0);
            M.Write32(p + 4, bBits);
            M.Write32(p + 8, cBits);
        }

        return true;
    }

    /// <summary>GetCharWidth32A, GetCharWidth32W: returns the widths of characters.</summary>
    [ExportAnsiAndWide]
    public static bool GetCharWidth32(uint hdc, uint first, uint last, uint pBuffer)
    {
        var dc = GetDc(hdc);
        if (dc == null || pBuffer == 0 || last < first)
        {
            return false;
        }

        uint w = (uint)dc.S.Font.CharWidth;
        for (uint i = 0; i <= last - first; i++)
        {
            M.Write32(pBuffer + (i * 4), w);
        }

        return true;
    }

    /// <summary>GetCharWidthA, GetCharWidthW: returns the widths of characters.</summary>
    [ExportAnsiAndWide]
    public static bool GetCharWidth(uint hdc, uint first, uint last, uint pBuffer) => GetCharWidth32(hdc, first, last, pBuffer);

    [Export]
    public static uint GetFontLanguageInfo(uint hdc) => 0;

    /// <summary>GetGlyphOutlineA, GetGlyphOutlineW: returns the metrics or the bitmap of a character.</summary>
    [ExportAnsiAndWide]
    public static uint GetGlyphOutline(uint hdc, uint uChar, uint format, uint lpgm, uint cjBuffer, uint pvBuffer, uint lpmat2)
    {
        const uint GDI_ERROR = 0xFFFFFFFF;
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return GDI_ERROR;
        }

        int w = dc.S.Font.CharWidth, h = dc.S.Font.PixelHeight;
        if (lpgm != 0)
        {
            M.Write32(lpgm + 0, (uint)w);
            M.Write32(lpgm + 4, (uint)h);
            M.Write32(lpgm + 8, 0);
            M.Write32(lpgm + 12, (uint)(int)Math.Round(h * 13.0 / 16.0));
            M.Write16(lpgm + 16, (ushort)w);
            M.Write16(lpgm + 18, 0);
        }

        if (format == 0)
        {
            return 0; // GGO_METRICS
        }

        int stride = ((w + 31) / 32) * 4;
        uint need = (uint)(stride * h);
        if (pvBuffer == 0)
        {
            return need;
        }

        if (cjBuffer < need)
        {
            return GDI_ERROR;
        }

        var rows = GlyphRows((char)uChar);
        M.Fill(pvBuffer, 0, need);
        for (int py = 0; py < h; py++)
        {
            byte rowBits = rows[py * 16 / h];
            for (int px = 0; px < w; px++)
            {
                if ((rowBits & (0x80 >> (px * 8 / w))) != 0)
                {
                    uint p = pvBuffer + (uint)((py * stride) + (px >> 3));
                    M.Write8(p, (byte)(M.Read8(p) | (0x80 >> (px & 7))));
                }
            }
        }

        return need;
    }

    /// <summary>GetKerningPairsA, GetKerningPairsW: returns the kerning pairs of the font.</summary>
    [ExportAnsiAndWide]
    public static uint GetKerningPairs(uint hdc, uint nPairs, uint lpKernPair) => 0;

    /// <summary>GetOutlineTextMetricsA, GetOutlineTextMetricsW: returns the metrics of an outline font.</summary>
    [ExportAnsiAndWide]
    public static uint GetOutlineTextMetrics(uint hdc, uint cbData, uint potm, bool wide) => GetOtmImpl(hdc, cbData, potm, wide: wide);

    [Export]
    public static int GetTextCharset(uint hdc) => GetDc(hdc)?.S.Font.CharSet ?? 0;

    [Export]
    public static int GetTextCharsetInfo(uint hdc, uint lpSig, uint dwFlags)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        if (lpSig != 0)
        {
            M.Fill(lpSig, 0, 24);
            M.Write32(lpSig + 16, 1); // fsCsb[0]: Latin 1 (cp1252)
        }

        return dc.S.Font.CharSet;
    }

    /// <summary>GetTextExtentExPointA, GetTextExtentExPointW: returns the size of a text and how many characters fit into a width.</summary>
    [ExportAnsiAndWide]
    public static bool GetTextExtentExPoint(uint hdc, uint pStr, int cchString, int nMaxExtent, uint lpnFit, uint alpDx, uint psz, bool wide) =>
        GetExImpl(hdc, pStr, cchString, nMaxExtent, lpnFit, alpDx, psz, wide: wide);

    /// <summary>GetTextExtentPoint32A, GetTextExtentPoint32W: returns the size of a text.</summary>
    [ExportAnsiAndWide]
    public static bool GetTextExtentPoint32(uint hdc, uint pStr, int c, uint psz, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0)
        {
            return false;
        }

        var (cx, cy) = MeasureText(dc, ReadText(pStr, c, wide: wide));
        WriteSize(psz, cx, cy);
        return true;
    }

    /// <summary>GetTextExtentPointA, GetTextExtentPointW: returns the size of a text.</summary>
    [ExportAnsiAndWide]
    public static bool GetTextExtentPoint(uint hdc, uint pStr, int c, uint psz, bool wide) => GetTextExtentPoint32(hdc, pStr, c, psz, wide);

    /// <summary>GetTextFaceA, GetTextFaceW: returns the name of the font.</summary>
    [ExportAnsiAndWide]
    public static int GetTextFace(uint hdc, int c, uint pName, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        string name = dc.S.Font.FaceName;
        if (pName == 0)
        {
            return name.Length + 1;
        }

        return (int)OutTrunc(name, pName, (uint)Math.Max(0, c), wide) + 1;
    }

    /// <summary>GetTextMetricsA, GetTextMetricsW: returns the metrics of the font.</summary>
    [ExportAnsiAndWide]
    public static bool GetTextMetrics(uint hdc, uint ptm, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || ptm == 0)
        {
            return false;
        }

        WriteTextMetrics(dc, ptm, wide: wide);
        return true;
    }

    [Export]
    public static bool TranslateCharsetInfo(uint lpSrc, uint lpCs, uint dwFlags)
    {
        if (lpCs == 0)
        {
            return false;
        }

        M.Write32(lpCs + 0, 0);    // ANSI_CHARSET
        M.Write32(lpCs + 4, 1252); // ciACP
        M.Fill(lpCs + 8, 0, 24);
        M.Write32(lpCs + 24, 1);
        return true;
    }
}
