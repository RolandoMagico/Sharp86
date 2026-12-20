using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: DIB headers, palettes and bit formats.</content>
public static partial class Gdi32
{
    public static uint[]? DecodeDibBits(GdiDc? dc, uint pbmi, uint pBits, out DibHeaderInfo info)
    {
        if (!ReadDibHeader(pbmi, out info) || pBits == 0)
        {
            return null;
        }

        return DecodeDibBits(info, ReadDibPalette(dc, pbmi, info, DIB_RGB_COLORS), pBits);
    }

    public static uint[] DecodeDibBits(in DibHeaderInfo info, uint[]? pal, uint pBits)
    {
        int w = info.Width, h = info.Height;
        var pixels = new uint[w * h];

        if (info.Compression == BI_RLE8 || info.Compression == BI_RLE4)
        {
            Array.Fill(pixels, pal != null && pal.Length > 0 ? pal[0] : 0xFF000000u);
            DecodeRle(pBits, w, h, info.TopDown, info.Compression == BI_RLE4, pal, pixels);
            return pixels;
        }

        int stride = DibStrideBytes(w, info.BitCount);
        for (int y = 0; y < h; y++)
        {
            int srcRow = info.TopDown ? y : (h - 1 - y);
            uint rowPtr = pBits + (uint)(srcRow * stride);
            for (int x = 0; x < w; x++)
            {
                uint c = info.BitCount switch
                {
                    32 => info.Compression == BI_BITFIELDS
                        ? UnpackBitfields(M.Read32(rowPtr + ((uint)x * 4)), info.MaskR, info.MaskG, info.MaskB)
                        : (M.Read32(rowPtr + ((uint)x * 4)) | 0xFF000000u),
                    24 => 0xFF000000u | ((uint)M.Read8(rowPtr + ((uint)x * 3) + 2) << 16)
                                      | ((uint)M.Read8(rowPtr + ((uint)x * 3) + 1) << 8)
                                      | M.Read8(rowPtr + ((uint)x * 3)),
                    16 => UnpackBitfields(M.Read16(rowPtr + ((uint)x * 2)), info.MaskR, info.MaskG, info.MaskB),
                    8 => PaletteLookup(pal, M.Read8(rowPtr + (uint)x)),
                    4 => PaletteLookup(pal, (x & 1) == 0 ? (M.Read8(rowPtr + (uint)(x >> 1)) >> 4) & 0xF : M.Read8(rowPtr + (uint)(x >> 1)) & 0xF),
                    1 => PaletteLookup(pal, (M.Read8(rowPtr + (uint)(x >> 3)) >> (7 - (x & 7))) & 1),
                    _ => 0xFF000000u,
                };
                pixels[(y * w) + x] = c;
            }
        }

        return pixels;
    }

    // ------------------------------------------------------------------ DIB / Bitfield helpers

    public static uint UnpackBitfields(uint raw, uint maskR, uint maskG, uint maskB)
    {
        static uint Extract(uint v, uint m)
        {
            if (m == 0)
            {
                return 0;
            }

            int shift = System.Numerics.BitOperations.TrailingZeroCount(m);
            int bits = System.Numerics.BitOperations.PopCount(m);
            uint val = (v & m) >> shift;
            return bits >= 8 ? (val >> (bits - 8)) & 0xFF : (val * 255u / Math.Max(1u, (1u << bits) - 1));
        }

        return 0xFF000000u | (Extract(raw, maskR) << 16) | (Extract(raw, maskG) << 8) | Extract(raw, maskB);
    }

    public static uint PackBitfields(uint bgra, uint maskR, uint maskG, uint maskB)
    {
        static uint Insert(uint c, uint m)
        {
            if (m == 0)
            {
                return 0;
            }

            int shift = System.Numerics.BitOperations.TrailingZeroCount(m);
            int bits = System.Numerics.BitOperations.PopCount(m);
            uint max = (1u << bits) - 1;
            uint v = ((c * max) + 127) / 255;
            return (v << shift) & m;
        }

        return Insert((bgra >> 16) & 0xFF, maskR) | Insert((bgra >> 8) & 0xFF, maskG) | Insert(bgra & 0xFF, maskB);
    }

    public static bool ReadDibHeader(uint pbmi, out DibHeaderInfo info)
    {
        info = default;
        if (pbmi == 0)
        {
            return false;
        }

        uint sz = M.Read32(pbmi);
        if (sz == 12)
        {
            // BITMAPCOREHEADER
            info.HeaderSize = 12;
            info.IsCore = true;
            info.Width = M.Read16(pbmi + 4);
            int h = M.Read16(pbmi + 6);
            info.Height = h;
            info.Planes = M.Read16(pbmi + 8);
            info.BitCount = M.Read16(pbmi + 10);
            return info.Width > 0 && info.Height > 0;
        }

        if (sz < 40)
        {
            return false;
        }

        info.HeaderSize = (int)sz;
        info.Width = (int)M.Read32(pbmi + 4);
        int rawH = (int)M.Read32(pbmi + 8);
        info.TopDown = rawH < 0;
        info.Height = Math.Abs(rawH);
        info.Planes = M.Read16(pbmi + 12);
        info.BitCount = M.Read16(pbmi + 14);
        info.Compression = M.Read32(pbmi + 16);
        info.ClrUsed = M.Read32(pbmi + 32);
        if (info.Compression == BI_BITFIELDS)
        {
            uint maskOff = sz >= 52 ? pbmi + 40 : pbmi + sz;
            info.MaskR = M.Read32(maskOff);
            info.MaskG = M.Read32(maskOff + 4);
            info.MaskB = M.Read32(maskOff + 8);
            if (sz == 40)
            {
                info.HeaderSize += 12;
            }
        }
        else if (info.BitCount == 16)
        {
            info.MaskR = 0x7C00;
            info.MaskG = 0x03E0;
            info.MaskB = 0x001F;
        }
        else if (info.BitCount == 32)
        {
            info.MaskR = 0x00FF0000;
            info.MaskG = 0x0000FF00;
            info.MaskB = 0x000000FF;
        }

        return info.Width > 0 && info.Height > 0;
    }

    public static uint[]? ReadDibPalette(GdiDc? dc, uint pbmi, in DibHeaderInfo info, uint usage)
    {
        if (info.BitCount > 8)
        {
            return null;
        }

        int nColors = info.ClrUsed != 0 ? (int)Math.Min(info.ClrUsed, 256u) : (1 << info.BitCount);
        uint palPtr = pbmi + (uint)info.HeaderSize;
        var pal = new uint[nColors];
        for (int i = 0; i < nColors; i++)
        {
            if (usage == DIB_PAL_COLORS)
            {
                int idx = M.Read16(palPtr + ((uint)i * 2));
                var p = dc?.S.Palette.Entries;
                pal[i] = p != null && (uint)idx < (uint)p.Length ? ColorRefToBgra(p[idx]) : 0xFF000000u;
            }
            else if (info.IsCore)
            {
                uint p = palPtr + ((uint)i * 3);
                pal[i] = 0xFF000000u | ((uint)M.Read8(p + 2) << 16) | ((uint)M.Read8(p + 1) << 8) | M.Read8(p);
            }
            else
            {
                uint q = M.Read32(palPtr + ((uint)i * 4));
                pal[i] = 0xFF000000u | (q & 0x00FFFFFFu);
            }
        }

        return pal;
    }

    public static int DibStrideBytes(int width, int bpp) => (((width * bpp) + 31) / 32) * 4;

    // ------------------------------------------------------------------ private helpers

    private static uint PaletteLookup(uint[]? pal, int idx)
    {
        if (pal != null && (uint)idx < (uint)pal.Length)
        {
            return pal[idx];
        }

        return idx == 0 ? 0xFF000000u : 0xFFFFFFFFu;
    }

    private static void DecodeRle(uint pBits, int w, int h, bool topDown, bool is4, uint[]? pal, uint[] pixels)
    {
        uint p = pBits;
        int x = 0, y = 0;
        while (y < h)
        {
            byte count = M.Read8(p++), val = M.Read8(p++);
            if (count > 0)
            {
                for (int i = 0; i < count && x < w; i++)
                {
                    int idx = is4 ? ((i & 1) == 0 ? (val >> 4) & 0xF : val & 0xF) : val;
                    int dstY = topDown ? y : (h - 1 - y);
                    if ((uint)dstY < (uint)h)
                    {
                        pixels[(dstY * w) + x] = PaletteLookup(pal, idx);
                    }

                    x++;
                }
            }
            else if (val == 0)
            {
                x = 0;
                y++;
            }
            else if (val == 1)
            {
                break;
            }
            else if (val == 2)
            {
                x += M.Read8(p++);
                y += M.Read8(p++);
            }
            else
            {
                int abs = val;
                for (int i = 0; i < abs; i++)
                {
                    int idx;
                    if (is4)
                    {
                        byte b = (i & 1) == 0 ? M.Read8(p) : M.Read8(p++);
                        idx = (i & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                        if (i == abs - 1 && (i & 1) == 0)
                        {
                            p++;
                        }
                    }
                    else
                    {
                        idx = M.Read8(p++);
                    }

                    int dstY = topDown ? y : (h - 1 - y);
                    if (x < w && (uint)dstY < (uint)h)
                    {
                        pixels[(dstY * w) + x] = PaletteLookup(pal, idx);
                    }

                    x++;
                }

                int bytesRead = is4 ? (abs + 1) / 2 : abs;
                if ((bytesRead & 1) != 0)
                {
                    p++;
                }
            }
        }
    }

    public struct DibHeaderInfo
    {
        public int Width;
        public int Height;
        public bool TopDown;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint ClrUsed;
        public uint MaskR;
        public uint MaskG;
        public uint MaskB;
        public int HeaderSize;
        public bool IsCore;
    }
}
