using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EnumFontFamiliesExA
{
    static readonly (string name, byte pitch)[] SystemFonts =
    [
        ("System", 0x22), ("Fixedsys", 0x31), ("Courier New", 0x31),
        ("Arial", 0x22), ("Times New Roman", 0x12), ("MS Sans Serif", 0x22), ("Terminal", 0x31)
    ];

    public static int Call(uint hdc, uint lpLogfont, uint lpProc, uint lParam, uint dwFlags) =>
        EnumImpl(hdc, lpLogfont != 0 ? A(lpLogfont + 28) : "", lpProc, lParam, wide: false);

    public static int EnumImpl(uint hdc, string? filter, uint lpProc, uint lParam, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || lpProc == 0) return 0;
        uint lfBuf = E.ProcessHeap.Alloc(96, true);
        uint tmBuf = E.ProcessHeap.Alloc(64, true);
        int ret = 1;
        try
        {
            foreach (var (name, pitch) in SystemFonts)
            {
                if (!string.IsNullOrEmpty(filter) && !string.Equals(filter, name, StringComparison.OrdinalIgnoreCase))
                    continue;
                var f = new GdiFont { Height = 16, Width = 8, FaceName = name, PitchAndFamily = pitch };
                WriteLogFont(f, lfBuf, wide);
                WriteTextMetrics(dc, tmBuf, wide);
                ret = (int)E.CallGuest(lpProc, lfBuf, tmBuf, 4u, lParam); // TRUETYPE_FONTTYPE
                if (ret == 0) break;
            }
        }
        finally { E.ProcessHeap.Free(lfBuf); E.ProcessHeap.Free(tmBuf); }
        return ret;
    }
}
