using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetGlyphOutlineA
{
    public static uint Call(uint hdc, uint uChar, uint format, uint lpgm, uint cjBuffer, uint pvBuffer, uint lpmat2)
    {
        const uint GDI_ERROR = 0xFFFFFFFF;
        var dc = GetDc(hdc);
        if (dc == null) return GDI_ERROR;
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
        if (format == 0) return 0; // GGO_METRICS
        int stride = ((w + 31) / 32) * 4;
        uint need = (uint)(stride * h);
        if (pvBuffer == 0) return need;
        if (cjBuffer < need) return GDI_ERROR;
        var rows = GlyphRows((char)uChar);
        M.Fill(pvBuffer, 0, need);
        for (int py = 0; py < h; py++)
        {
            byte rowBits = rows[py * 16 / h];
            for (int px = 0; px < w; px++)
            {
                if ((rowBits & (0x80 >> (px * 8 / w))) != 0)
                {
                    uint p = pvBuffer + (uint)(py * stride + (px >> 3));
                    M.Write8(p, (byte)(M.Read8(p) | (0x80 >> (px & 7))));
                }
            }
        }
        return need;
    }
}
