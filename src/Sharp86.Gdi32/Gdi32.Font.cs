using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: creating, enumerating and installing fonts.</content>
public static partial class Gdi32
{
    private static readonly (string name, byte pitch)[] SystemFonts =
    [
        ("System", 0x22), ("Fixedsys", 0x31), ("Courier New", 0x31),
        ("Arial", 0x22), ("Times New Roman", 0x12), ("MS Sans Serif", 0x22), ("Terminal", 0x31),
    ];

    public static int EnumImpl(uint hdc, string? filter, uint lpProc, uint lParam, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || lpProc == 0)
        {
            return 0;
        }

        uint lfBuf = E.ProcessHeap.Alloc(96, true);
        uint tmBuf = E.ProcessHeap.Alloc(64, true);
        int ret = 1;
        try
        {
            foreach (var (name, pitch) in SystemFonts)
            {
                if (!string.IsNullOrEmpty(filter) && !string.Equals(filter, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var f = new GdiFont { Height = 16, Width = 8, FaceName = name, PitchAndFamily = pitch };
                WriteLogFont(f, lfBuf, wide);
                WriteTextMetrics(dc, tmBuf, wide);
                ret = (int)E.CallGuest(lpProc, lfBuf, tmBuf, 4u, lParam); // TRUETYPE_FONTTYPE
                if (ret == 0)
                {
                    break;
                }
            }
        }
        finally
        {
            E.ProcessHeap.Free(lfBuf);
            E.ProcessHeap.Free(tmBuf);
        }

        return ret;
    }

    public static void WriteLogFont(GdiFont f, uint p, bool wide)
    {
        M.Write32(p + 0, (uint)f.Height);
        M.Write32(p + 4, (uint)f.Width);
        M.Write32(p + 8, (uint)f.Escapement);
        M.Write32(p + 12, (uint)f.Orientation);
        M.Write32(p + 16, (uint)f.Weight);
        M.Write8(p + 20, f.Italic);
        M.Write8(p + 21, f.Underline);
        M.Write8(p + 22, f.StrikeOut);
        M.Write8(p + 23, f.CharSet);
        M.Write8(p + 24, f.OutPrecision);
        M.Write8(p + 25, f.ClipPrecision);
        M.Write8(p + 26, f.Quality);
        M.Write8(p + 27, f.PitchAndFamily);
        string face = f.FaceName.Length > 31 ? f.FaceName[..31] : f.FaceName;
        if (wide)
        {
            M.Fill(p + 28, 0, 64);
            M.WriteUtf16(p + 28, face);
        }
        else
        {
            M.Fill(p + 28, 0, 32);
            var bytes = Sharp86.Runtime.Emulator.Ansi.GetBytes(face);
            M.Write(p + 28, bytes.AsSpan(0, Math.Min(31, bytes.Length)));
        }
    }

    public static GdiFont ReadLogFont(uint p, bool wide) => new()
    {
        Height = (int)M.Read32(p + 0),
        Width = (int)M.Read32(p + 4),
        Escapement = (int)M.Read32(p + 8),
        Orientation = (int)M.Read32(p + 12),
        Weight = (int)M.Read32(p + 16),
        Italic = M.Read8(p + 20),
        Underline = M.Read8(p + 21),
        StrikeOut = M.Read8(p + 22),
        CharSet = M.Read8(p + 23),
        OutPrecision = M.Read8(p + 24),
        ClipPrecision = M.Read8(p + 25),
        Quality = M.Read8(p + 26),
        PitchAndFamily = M.Read8(p + 27),
        FaceName = wide ? U(p + 28) : A(p + 28),
    };

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint AddFontMemResourceEx(uint pFileView, uint cjSize, uint pvResrved, uint pNumFonts)
    {
        if (pNumFonts != 0)
        {
            M.Write32(pNumFonts, 1);
        }

        return 0x30001;
    }

    [Export]
    public static int AddFontResourceA(uint pFileName) => 1;

    [Export]
    public static int AddFontResourceExA(uint name, uint fl, uint res) => 1;

    [Export]
    public static int AddFontResourceExW(uint name, uint fl, uint res) => 1;

    [Export]
    public static int AddFontResourceW(uint pFileName) => 1;

    [Export]
    public static uint CreateFontA(
        int cHeight,
        int cWidth,
        int cEscapement,
        int cOrientation,
        int cWeight,
        uint bItalic,
        uint bUnderline,
        uint bStrikeOut,
        uint iCharSet,
        uint iOutPrecision,
        uint iClipPrecision,
        uint iQuality,
        uint iPitchAndFamily,
        uint pszFaceName)
    {
        var font = new GdiFont
        {
            Height = cHeight,
            Width = cWidth,
            Escapement = cEscapement,
            Orientation = cOrientation,
            Weight = cWeight == 0 ? 400 : cWeight,
            Italic = (byte)bItalic,
            Underline = (byte)bUnderline,
            StrikeOut = (byte)bStrikeOut,
            CharSet = (byte)iCharSet,
            OutPrecision = (byte)iOutPrecision,
            ClipPrecision = (byte)iClipPrecision,
            Quality = (byte)iQuality,
            PitchAndFamily = (byte)iPitchAndFamily,
            FaceName = pszFaceName != 0 ? A(pszFaceName) : "System",
        };
        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }

    [Export]
    public static uint CreateFontIndirectA(uint pLogFont)
    {
        if (pLogFont == 0)
        {
            return 0;
        }

        var font = ReadLogFont(pLogFont, wide: false);
        if (font.Weight == 0)
        {
            font.Weight = 400;
        }

        if (string.IsNullOrEmpty(font.FaceName))
        {
            font.FaceName = "System";
        }

        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }

    [Export]
    public static uint CreateFontIndirectW(uint pLogFont)
    {
        if (pLogFont == 0)
        {
            return 0;
        }

        var font = ReadLogFont(pLogFont, wide: true);
        if (font.Weight == 0)
        {
            font.Weight = 400;
        }

        if (string.IsNullOrEmpty(font.FaceName))
        {
            font.FaceName = "System";
        }

        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }

    [Export]
    public static uint CreateFontW(
        int cHeight,
        int cWidth,
        int cEscapement,
        int cOrientation,
        int cWeight,
        uint bItalic,
        uint bUnderline,
        uint bStrikeOut,
        uint iCharSet,
        uint iOutPrecision,
        uint iClipPrecision,
        uint iQuality,
        uint iPitchAndFamily,
        uint pszFaceName)
    {
        var font = new GdiFont
        {
            Height = cHeight,
            Width = cWidth,
            Escapement = cEscapement,
            Orientation = cOrientation,
            Weight = cWeight == 0 ? 400 : cWeight,
            Italic = (byte)bItalic,
            Underline = (byte)bUnderline,
            StrikeOut = (byte)bStrikeOut,
            CharSet = (byte)iCharSet,
            OutPrecision = (byte)iOutPrecision,
            ClipPrecision = (byte)iClipPrecision,
            Quality = (byte)iQuality,
            PitchAndFamily = (byte)iPitchAndFamily,
            FaceName = pszFaceName != 0 ? U(pszFaceName) : "System",
        };
        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }

    [Export]
    public static int EnumFontFamiliesA(uint hdc, uint pFamily, uint lpProc, uint lParam) =>
        EnumImpl(hdc, pFamily != 0 ? A(pFamily) : string.Empty, lpProc, lParam, wide: false);

    [Export]
    public static int EnumFontFamiliesExA(uint hdc, uint lpLogfont, uint lpProc, uint lParam, uint dwFlags) =>
        EnumImpl(hdc, lpLogfont != 0 ? A(lpLogfont + 28) : string.Empty, lpProc, lParam, wide: false);

    [Export]
    public static int EnumFontFamiliesExW(uint hdc, uint lpLogfont, uint lpProc, uint lParam, uint dwFlags) =>
        EnumImpl(hdc, lpLogfont != 0 ? U(lpLogfont + 28) : string.Empty, lpProc, lParam, wide: true);

    [Export]
    public static int EnumFontFamiliesW(uint hdc, uint pFamily, uint lpProc, uint lParam) =>
        EnumImpl(hdc, pFamily != 0 ? U(pFamily) : string.Empty, lpProc, lParam, wide: true);

    [Export]
    public static int EnumFontsA(uint hdc, uint pFaceName, uint lpProc, uint lParam) =>
        EnumImpl(hdc, pFaceName != 0 ? A(pFaceName) : string.Empty, lpProc, lParam, wide: false);

    [Export]
    public static int EnumFontsW(uint hdc, uint pFaceName, uint lpProc, uint lParam) =>
        EnumImpl(hdc, pFaceName != 0 ? U(pFaceName) : string.Empty, lpProc, lParam, wide: true);

    [Export]
    public static uint GetFontData(uint hdc, uint dwTable, uint dwOffset, uint pvBuffer, uint cjBuffer) => 0xFFFFFFFF;

    [Export]
    public static bool RemoveFontMemResourceEx(uint h) => true;

    [Export]
    public static bool RemoveFontResourceA(uint pFileName) => true;

    [Export]
    public static bool RemoveFontResourceExA(uint name, uint fl, uint res) => true;

    [Export]
    public static bool RemoveFontResourceExW(uint name, uint fl, uint res) => true;

    [Export]
    public static bool RemoveFontResourceW(uint pFileName) => true;

    [Export]
    public static uint SetMapperFlags(uint hdc, uint flags) => 0;
}
