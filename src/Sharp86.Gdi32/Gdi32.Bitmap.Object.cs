using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: the bitmap object.</summary>
public static partial class Gdi32
{
    public sealed class GdiBitmap : GdiObject
    {
        public override uint ObjectType => OBJ_BITMAP;
        public int Width;
        public int Height;
        public ushort Planes = 1;
        public ushort BitsPerPixel = 32;
        public int WidthBytes => ((Width * BitsPerPixel + 15) / 16) * 2;
        public int DimWidth;
        public int DimHeight;

        // Backing storage for non-DIBSection bitmaps (0xAARRGGBB, top-down, lazy)
        public uint[]? Pixels;

        // Backing storage for DIBSection (in guest memory)
        public bool IsDibSection;
        public uint DibBitsPtr;
        public int DibStride;
        public bool DibTopDown;
        public uint DibCompression;
        public uint MaskR = 0x00FF0000;
        public uint MaskG = 0x0000FF00;
        public uint MaskB = 0x000000FF;
        public uint[]? DibPalette; // BGRA 0xFFRRGGBB
        public bool OwnsGuestMemory;
        public uint DibSectionHandle;
        public uint DibSectionOffset;

        public uint[] EnsurePixels()
        {
            if (Pixels == null)
            {
                Pixels = new uint[Math.Max(1, Width * Height)];
                if (BitsPerPixel == 1)
                {
                    Array.Fill(Pixels, 0xFF000000u);
                }
            }
            return Pixels;
        }

        public uint GetPixelBgra(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            {
                return 0;
            }

            if (IsDibSection && DibBitsPtr != 0)
            {
                return ReadDibPixel(x, y);
            }

            if (Pixels == null)
            {
                return BitsPerPixel == 1 ? 0xFF000000u : 0u;
            }

            return Pixels[y * Width + x];
        }

        public void SetPixelBgra(int x, int y, uint bgra)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            {
                return;
            }

            if (IsDibSection && DibBitsPtr != 0)
            {
                WriteDibPixel(x, y, bgra);
                return;
            }
            var px = EnsurePixels();
            px[y * Width + x] = BitsPerPixel == 1
                ? ((bgra & 0xFFFFFF) == 0 ? 0xFF000000u : 0xFFFFFFFFu)
                : bgra;
        }

        uint RowAddr(int y)
        {
            int row = DibTopDown ? y : (Height - 1 - y);
            return DibBitsPtr + (uint)(row * DibStride);
        }

        uint ReadDibPixel(int x, int y)
        {
            uint row = RowAddr(y);
            switch (BitsPerPixel)
            {
                case 32:
                    uint v32 = M.Read32(row + (uint)x * 4);
                    if (DibCompression == BI_BITFIELDS)
                    {
                        return UnpackBitfields(v32, MaskR, MaskG, MaskB);
                    }

                    return (v32 & 0xFF000000u) == 0 ? (v32 | 0xFF000000u) : v32;
                case 24:
                    {
                        uint p = row + (uint)x * 3;
                        byte b = M.Read8(p), g = M.Read8(p + 1), r = M.Read8(p + 2);
                        return 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
                    }
                case 16:
                    {
                        ushort v16 = M.Read16(row + (uint)x * 2);
                        return DibCompression == BI_BITFIELDS
                            ? UnpackBitfields(v16, MaskR, MaskG, MaskB)
                            : UnpackBitfields(v16, 0x7C00, 0x03E0, 0x001F);
                    }
                case 8:
                    return PaletteColor(M.Read8(row + (uint)x));
                case 4:
                    {
                        byte b = M.Read8(row + (uint)(x >> 1));
                        int idx = (x & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                        return PaletteColor(idx);
                    }
                case 1:
                    {
                        byte b = M.Read8(row + (uint)(x >> 3));
                        int idx = (b >> (7 - (x & 7))) & 1;
                        return PaletteColor(idx);
                    }
                default:
                    return 0xFF000000u;
            }
        }

        void WriteDibPixel(int x, int y, uint bgra)
        {
            uint row = RowAddr(y);
            switch (BitsPerPixel)
            {
                case 32:
                    M.Write32(row + (uint)x * 4, DibCompression == BI_BITFIELDS
                        ? PackBitfields(bgra, MaskR, MaskG, MaskB)
                        : bgra);
                    break;
                case 24:
                    {
                        uint p = row + (uint)x * 3;
                        M.Write8(p, (byte)bgra);
                        M.Write8(p + 1, (byte)(bgra >> 8));
                        M.Write8(p + 2, (byte)(bgra >> 16));
                        break;
                    }
                case 16:
                    {
                        uint v = DibCompression == BI_BITFIELDS
                            ? PackBitfields(bgra, MaskR, MaskG, MaskB)
                            : PackBitfields(bgra, 0x7C00, 0x03E0, 0x001F);
                        M.Write16(row + (uint)x * 2, (ushort)v);
                        break;
                    }
                case 8:
                    M.Write8(row + (uint)x, (byte)NearestPaletteIndex(bgra));
                    break;
                case 4:
                    {
                        uint p = row + (uint)(x >> 1);
                        byte old = M.Read8(p);
                        byte idx = (byte)(NearestPaletteIndex(bgra) & 0xF);
                        M.Write8(p, (byte)((x & 1) == 0 ? ((old & 0x0F) | (idx << 4)) : ((old & 0xF0) | idx)));
                        break;
                    }
                case 1:
                    {
                        uint p = row + (uint)(x >> 3);
                        byte old = M.Read8(p);
                        int bit = 7 - (x & 7);
                        int idx = NearestPaletteIndex(bgra) & 1;
                        M.Write8(p, (byte)(idx != 0 ? (old | (1 << bit)) : (old & ~(1 << bit))));
                        break;
                    }
            }
        }

        uint PaletteColor(int idx)
        {
            if (DibPalette != null && (uint)idx < (uint)DibPalette.Length)
            {
                return DibPalette[idx];
            }

            if (BitsPerPixel == 1)
            {
                return idx == 0 ? 0xFF000000u : 0xFFFFFFFFu;
            }

            uint g = (uint)(idx & 0xFF);
            return 0xFF000000u | (g << 16) | (g << 8) | g;
        }

        int NearestPaletteIndex(uint bgra)
        {
            if (DibPalette == null || DibPalette.Length == 0)
            {
                int lum = ((int)((bgra >> 16) & 0xFF) * 77 + (int)((bgra >> 8) & 0xFF) * 150 + (int)(bgra & 0xFF) * 29) >> 8;
                return BitsPerPixel == 1 ? (lum >= 128 ? 1 : 0) : lum;
            }
            int r = (int)((bgra >> 16) & 0xFF), g = (int)((bgra >> 8) & 0xFF), b = (int)(bgra & 0xFF);
            int best = 0, bestDist = int.MaxValue;
            for (int i = 0; i < DibPalette.Length; i++)
            {
                uint c = DibPalette[i];
                int dr = r - (int)((c >> 16) & 0xFF), dg = g - (int)((c >> 8) & 0xFF), db = b - (int)(c & 0xFF);
                int d = dr * dr + dg * dg + db * db;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                    if (d == 0)
                    {
                        break;
                    }
                }
            }
            return best;
        }

        public override void OnDelete()
        {
            if (OwnsGuestMemory && DibBitsPtr != 0)
            {
                E.Space.Release(DibBitsPtr);
                DibBitsPtr = 0;
            }
        }
    }
}
