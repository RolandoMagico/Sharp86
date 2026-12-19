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

        public int WidthBytes => (((this.Width * this.BitsPerPixel) + 15) / 16) * 2;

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
            if (this.Pixels == null)
            {
                this.Pixels = new uint[Math.Max(1, this.Width * this.Height)];
                if (this.BitsPerPixel == 1)
                {
                    Array.Fill(this.Pixels, 0xFF000000u);
                }
            }

            return this.Pixels;
        }

        public uint GetPixelBgra(int x, int y)
        {
            if ((uint)x >= (uint)this.Width || (uint)y >= (uint)this.Height)
            {
                return 0;
            }

            if (this.IsDibSection && this.DibBitsPtr != 0)
            {
                return this.ReadDibPixel(x, y);
            }

            if (this.Pixels == null)
            {
                return this.BitsPerPixel == 1 ? 0xFF000000u : 0u;
            }

            return this.Pixels[(y * this.Width) + x];
        }

        public void SetPixelBgra(int x, int y, uint bgra)
        {
            if ((uint)x >= (uint)this.Width || (uint)y >= (uint)this.Height)
            {
                return;
            }

            if (this.IsDibSection && this.DibBitsPtr != 0)
            {
                this.WriteDibPixel(x, y, bgra);
                return;
            }

            var px = this.EnsurePixels();
            px[(y * this.Width) + x] = this.BitsPerPixel == 1
                ? ((bgra & 0xFFFFFF) == 0 ? 0xFF000000u : 0xFFFFFFFFu)
                : bgra;
        }

        private uint RowAddr(int y)
        {
            int row = this.DibTopDown ? y : (this.Height - 1 - y);
            return this.DibBitsPtr + (uint)(row * this.DibStride);
        }

        private uint ReadDibPixel(int x, int y)
        {
            uint row = this.RowAddr(y);
            switch (this.BitsPerPixel)
            {
                case 32:
                    uint v32 = M.Read32(row + ((uint)x * 4));
                    if (this.DibCompression == BI_BITFIELDS)
                    {
                        return UnpackBitfields(v32, this.MaskR, this.MaskG, this.MaskB);
                    }

                    return (v32 & 0xFF000000u) == 0 ? (v32 | 0xFF000000u) : v32;
                case 24:
                    {
                        uint p = row + ((uint)x * 3);
                        byte b = M.Read8(p), g = M.Read8(p + 1), r = M.Read8(p + 2);
                        return 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
                    }

                case 16:
                    {
                        ushort v16 = M.Read16(row + ((uint)x * 2));
                        return this.DibCompression == BI_BITFIELDS
                            ? UnpackBitfields(v16, this.MaskR, this.MaskG, this.MaskB)
                            : UnpackBitfields(v16, 0x7C00, 0x03E0, 0x001F);
                    }

                case 8:
                    return this.PaletteColor(M.Read8(row + (uint)x));
                case 4:
                    {
                        byte b = M.Read8(row + (uint)(x >> 1));
                        int idx = (x & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                        return this.PaletteColor(idx);
                    }

                case 1:
                    {
                        byte b = M.Read8(row + (uint)(x >> 3));
                        int idx = (b >> (7 - (x & 7))) & 1;
                        return this.PaletteColor(idx);
                    }

                default:
                    return 0xFF000000u;
            }
        }

        private void WriteDibPixel(int x, int y, uint bgra)
        {
            uint row = this.RowAddr(y);
            switch (this.BitsPerPixel)
            {
                case 32:
                    M.Write32(row + ((uint)x * 4), this.DibCompression == BI_BITFIELDS
                        ? PackBitfields(bgra, this.MaskR, this.MaskG, this.MaskB)
                        : bgra);
                    break;
                case 24:
                    {
                        uint p = row + ((uint)x * 3);
                        M.Write8(p, (byte)bgra);
                        M.Write8(p + 1, (byte)(bgra >> 8));
                        M.Write8(p + 2, (byte)(bgra >> 16));
                        break;
                    }

                case 16:
                    {
                        uint v = this.DibCompression == BI_BITFIELDS
                            ? PackBitfields(bgra, this.MaskR, this.MaskG, this.MaskB)
                            : PackBitfields(bgra, 0x7C00, 0x03E0, 0x001F);
                        M.Write16(row + ((uint)x * 2), (ushort)v);
                        break;
                    }

                case 8:
                    M.Write8(row + (uint)x, (byte)this.NearestPaletteIndex(bgra));
                    break;
                case 4:
                    {
                        uint p = row + (uint)(x >> 1);
                        byte old = M.Read8(p);
                        byte idx = (byte)(this.NearestPaletteIndex(bgra) & 0xF);
                        M.Write8(p, (byte)((x & 1) == 0 ? ((old & 0x0F) | (idx << 4)) : ((old & 0xF0) | idx)));
                        break;
                    }

                case 1:
                    {
                        uint p = row + (uint)(x >> 3);
                        byte old = M.Read8(p);
                        int bit = 7 - (x & 7);
                        int idx = this.NearestPaletteIndex(bgra) & 1;
                        M.Write8(p, (byte)(idx != 0 ? (old | (1 << bit)) : (old & ~(1 << bit))));
                        break;
                    }
            }
        }

        private uint PaletteColor(int idx)
        {
            if (this.DibPalette != null && (uint)idx < (uint)this.DibPalette.Length)
            {
                return this.DibPalette[idx];
            }

            if (this.BitsPerPixel == 1)
            {
                return idx == 0 ? 0xFF000000u : 0xFFFFFFFFu;
            }

            uint g = (uint)(idx & 0xFF);
            return 0xFF000000u | (g << 16) | (g << 8) | g;
        }

        private int NearestPaletteIndex(uint bgra)
        {
            if (this.DibPalette == null || this.DibPalette.Length == 0)
            {
                int lum = (((int)((bgra >> 16) & 0xFF) * 77) + ((int)((bgra >> 8) & 0xFF) * 150) + ((int)(bgra & 0xFF) * 29)) >> 8;
                return this.BitsPerPixel == 1 ? (lum >= 128 ? 1 : 0) : lum;
            }

            int r = (int)((bgra >> 16) & 0xFF), g = (int)((bgra >> 8) & 0xFF), b = (int)(bgra & 0xFF);
            int best = 0, bestDist = int.MaxValue;
            for (int i = 0; i < this.DibPalette.Length; i++)
            {
                uint c = this.DibPalette[i];
                int dr = r - (int)((c >> 16) & 0xFF), dg = g - (int)((c >> 8) & 0xFF), db = b - (int)(c & 0xFF);
                int d = (dr * dr) + (dg * dg) + (db * db);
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
            if (this.OwnsGuestMemory && this.DibBitsPtr != 0)
            {
                E.Space.Release(this.DibBitsPtr);
                this.DibBitsPtr = 0;
            }
        }
    }
}
