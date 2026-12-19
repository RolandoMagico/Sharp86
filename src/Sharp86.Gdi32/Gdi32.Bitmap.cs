using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: device-dependent bitmaps.</summary>
public static partial class Gdi32
{
    public static int WriteBitsToBitmap(GdiBitmap bmp, uint pBits, int cb)
    {
        int stride = bmp.WidthBytes;
        int total = Math.Min(cb, stride * bmp.Height);
        for (int y = 0; y < bmp.Height; y++)
        {
            int rowOff = y * stride;
            if (rowOff >= total)
            {
                break;
            }

            for (int x = 0; x < bmp.Width; x++)
            {
                if (bmp.BitsPerPixel == 32 && rowOff + (x * 4) + 3 < total)
                {
                    bmp.SetPixelBgra(x, y, M.Read32(pBits + (uint)(rowOff + (x * 4))) | 0xFF000000u);
                }
                else if (bmp.BitsPerPixel == 24 && rowOff + (x * 3) + 2 < total)
                {
                    uint p = pBits + (uint)(rowOff + (x * 3));
                    bmp.SetPixelBgra(x, y, 0xFF000000u | ((uint)M.Read8(p + 2) << 16) | ((uint)M.Read8(p + 1) << 8) | M.Read8(p));
                }
                else if (bmp.BitsPerPixel == 16 && rowOff + (x * 2) + 1 < total)
                {
                    bmp.SetPixelBgra(x, y, UnpackBitfields(M.Read16(pBits + (uint)(rowOff + (x * 2))), 0x7C00, 0x03E0, 0x001F));
                }
                else if (bmp.BitsPerPixel == 1 && rowOff + (x >> 3) < total)
                {
                    byte b = M.Read8(pBits + (uint)(rowOff + (x >> 3)));
                    bool on = (b & (0x80 >> (x & 7))) != 0;
                    bmp.SetPixelBgra(x, y, on ? 0xFFFFFFFFu : 0xFF000000u);
                }
            }
        }

        return total;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateBitmap(int width, int height, uint planes, uint bitCount, uint pBits)
    {
        if (width < 0 || height < 0)
        {
            return 0;
        }

        int w = Math.Max(1, width), h = Math.Max(1, height);
        ushort bpp = (ushort)(bitCount == 0 ? 1 : bitCount);
        var bmp = new GdiBitmap { Width = w, Height = h, Planes = (ushort)Math.Max(1u, planes), BitsPerPixel = bpp };
        if (pBits != 0 && width > 0 && height > 0)
        {
            int stride = bmp.WidthBytes;
            WriteBitsToBitmap(bmp, pBits, stride * h);
        }

        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }

    [Export]
    public static uint CreateBitmapIndirect(uint pbm)
    {
        if (pbm == 0)
        {
            return 0;
        }

        int w = (int)M.Read32(pbm + 4);
        int h = (int)M.Read32(pbm + 8);
        ushort planes = M.Read16(pbm + 16);
        ushort bpp = M.Read16(pbm + 18);
        uint bits = M.Read32(pbm + 20);
        return CreateBitmap(w, h, planes, bpp, bits);
    }

    [Export]
    public static uint CreateCompatibleBitmap(uint hdc, int cx, int cy)
    {
        var dc = GetDc(hdc);
        if (dc == null || cx < 0 || cy < 0)
        {
            return 0;
        }

        ushort bpp = dc.IsMemory ? dc.Surface.BitsPerPixel : (ushort)32;
        var bmp = new GdiBitmap { Width = Math.Max(1, cx), Height = Math.Max(1, cy), Planes = 1, BitsPerPixel = bpp };
        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }

    [Export]
    public static int GetBitmapBits(uint hbm, int cb, uint pBits)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null)
        {
            return 0;
        }

        int stride = bmp.WidthBytes;
        int total = stride * bmp.Height;
        if (pBits == 0)
        {
            return total;
        }

        int written = 0;
        for (int y = 0; y < bmp.Height && written < cb; y++)
        {
            for (int byteIdx = 0; byteIdx < stride && written < cb; byteIdx++)
            {
                byte val = 0;
                if (bmp.BitsPerPixel == 32)
                {
                    int x = byteIdx >> 2;
                    uint c = x < bmp.Width ? bmp.GetPixelBgra(x, y) : 0;
                    val = (byte)((c >> ((byteIdx & 3) * 8)) & 0xFF);
                }
                else if (bmp.BitsPerPixel == 24)
                {
                    int x = byteIdx / 3;
                    if (x < bmp.Width)
                    {
                        uint c = bmp.GetPixelBgra(x, y);
                        val = (byte)((c >> ((byteIdx % 3) * 8)) & 0xFF);
                    }
                }
                else if (bmp.BitsPerPixel == 1)
                {
                    for (int bit = 0; bit < 8; bit++)
                    {
                        int x = (byteIdx * 8) + bit;
                        if (x < bmp.Width && (bmp.GetPixelBgra(x, y) & 0xFFFFFF) != 0)
                        {
                            val |= (byte)(0x80 >> bit);
                        }
                    }
                }

                M.Write8(pBits + (uint)written, val);
                written++;
            }
        }

        return written;
    }

    [Export]
    public static bool GetBitmapDimensionEx(uint hbm, uint psz)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || psz == 0)
        {
            return false;
        }

        WriteSize(psz, bmp.DimWidth, bmp.DimHeight);
        return true;
    }

    [Export]
    public static int SetBitmapBits(uint hbm, int cb, uint pBits)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || pBits == 0 || cb <= 0)
        {
            return 0;
        }

        return WriteBitsToBitmap(bmp, pBits, cb);
    }

    [Export]
    public static bool SetBitmapDimensionEx(uint hbm, int w, int h, uint psz)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null)
        {
            return false;
        }

        if (psz != 0)
        {
            WriteSize(psz, bmp.DimWidth, bmp.DimHeight);
        }

        bmp.DimWidth = w;
        bmp.DimHeight = h;
        return true;
    }
}
