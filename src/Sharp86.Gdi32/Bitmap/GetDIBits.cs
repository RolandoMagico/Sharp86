using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDIBits
{
    public static int Call(uint hdc, uint hbm, uint start, uint cLines, uint pBits, uint pbmi, uint usage)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || pbmi == 0) return 0;
        uint sz = M.Read32(pbmi);
        if (sz < 40) return 0;

        ushort reqBpp = M.Read16(pbmi + 14);
        if (pBits == 0 || reqBpp == 0)
        {
            ushort bpp = reqBpp == 0 ? bmp.BitsPerPixel : reqBpp;
            int stride0 = DibStrideBytes(bmp.Width, bpp);
            M.Write32(pbmi + 4, (uint)bmp.Width);
            M.Write32(pbmi + 8, (uint)bmp.Height);
            M.Write16(pbmi + 12, 1);
            M.Write16(pbmi + 14, bpp);
            M.Write32(pbmi + 16, BI_RGB);
            M.Write32(pbmi + 20, (uint)(stride0 * bmp.Height));
            if (pBits == 0) return 1;
        }

        if (!ReadDibHeader(pbmi, out var info)) return 0;
        if (info.BitCount <= 8)
        {
            uint palPtr = pbmi + (uint)info.HeaderSize;
            int nColors = info.ClrUsed != 0 ? (int)Math.Min(info.ClrUsed, 256u) : (1 << info.BitCount);
            for (int i = 0; i < nColors; i++)
            {
                uint c = bmp.DibPalette != null && i < bmp.DibPalette.Length
                    ? (bmp.DibPalette[i] & 0x00FFFFFFu)
                    : info.BitCount == 1
                        ? (i == 0 ? 0u : 0x00FFFFFFu)
                        : (uint)(i * 0x010101u * (255 / Math.Max(1, nColors - 1)));
                if (info.IsCore)
                {
                    M.Write8(palPtr + (uint)i * 3, (byte)c);
                    M.Write8(palPtr + (uint)i * 3 + 1, (byte)(c >> 8));
                    M.Write8(palPtr + (uint)i * 3 + 2, (byte)(c >> 16));
                }
                else M.Write32(palPtr + (uint)i * 4, c);
            }
        }
        int stride = DibStrideBytes(bmp.Width, info.BitCount);
        int end = (int)Math.Min((uint)bmp.Height, start + cLines);
        int copied = 0;

        for (int line = (int)start; line < end; line++)
        {
            int srcY = info.TopDown ? line : (bmp.Height - 1 - line);
            uint dstRow = pBits + (uint)((line - (int)start) * stride);
            for (int x = 0; x < Math.Min(bmp.Width, info.Width); x++)
            {
                uint c = bmp.GetPixelBgra(x, srcY);
                switch (info.BitCount)
                {
                    case 32:
                        M.Write32(dstRow + (uint)x * 4, info.Compression == BI_BITFIELDS
                            ? PackBitfields(c, info.MaskR, info.MaskG, info.MaskB) : c);
                        break;
                    case 24:
                        M.Write8(dstRow + (uint)x * 3, (byte)c);
                        M.Write8(dstRow + (uint)x * 3 + 1, (byte)(c >> 8));
                        M.Write8(dstRow + (uint)x * 3 + 2, (byte)(c >> 16));
                        break;
                    case 16:
                        M.Write16(dstRow + (uint)x * 2, (ushort)PackBitfields(c, info.MaskR, info.MaskG, info.MaskB));
                        break;
                    case 8:
                    {
                        byte lum = (byte)(((c >> 16 & 0xFF) * 77 + (c >> 8 & 0xFF) * 150 + (c & 0xFF) * 29) >> 8);
                        M.Write8(dstRow + (uint)x, lum);
                        break;
                    }
                    case 1:
                    {
                        uint p = dstRow + (uint)(x >> 3);
                        byte old = M.Read8(p);
                        int bit = 7 - (x & 7);
                        bool on = (c & 0xFFFFFF) != 0;
                        M.Write8(p, (byte)(on ? (old | (1 << bit)) : (old & ~(1 << bit))));
                        break;
                    }
                }
            }
            copied++;
        }
        return copied;
    }
}
