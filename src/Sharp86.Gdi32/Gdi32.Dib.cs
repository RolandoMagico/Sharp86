using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: device-independent bitmaps.</content>
public static partial class Gdi32
{
    public const uint CBM_INIT = 4;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateDIBitmap(uint hdc, uint pbmih, uint initFlags, uint pBits, uint pbmi, uint usage)
    {
        if (!ReadDibHeader(pbmih, out var info))
        {
            return 0;
        }

        var dc = GetDc(hdc);
        ushort bpp = dc?.IsMemory == true ? dc.Surface.BitsPerPixel : (ushort)32;
        var bmp = new GdiBitmap { Width = info.Width, Height = info.Height, Planes = 1, BitsPerPixel = bpp };
        if ((initFlags & CBM_INIT) != 0 && pBits != 0 && pbmi != 0)
        {
            var decoded = DecodeDibBits(dc, pbmi, pBits, out _);
            if (decoded != null)
            {
                bmp.Pixels = decoded;
            }
        }

        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }

    [Export]
    public static uint CreateDIBPatternBrush(uint hPackedDib, uint usage) => CreateDIBPatternBrushPt(hPackedDib, usage);

    [Export]
    public static uint CreateDIBPatternBrushPt(uint pPackedDib, uint usage)
    {
        if (!ReadDibHeader(pPackedDib, out var info))
        {
            return 0;
        }

        int palCount = info.BitCount <= 8 ? (info.ClrUsed != 0 ? (int)info.ClrUsed : (1 << info.BitCount)) : 0;
        int palEntrySize = usage == DIB_PAL_COLORS ? 2 : (info.IsCore ? 3 : 4);
        uint pBits = pPackedDib + (uint)info.HeaderSize + (uint)(palCount * palEntrySize);
        var pixels = DecodeDibBits(null, pPackedDib, pBits, out _);
        if (pixels == null)
        {
            return 0;
        }

        var bmp = new GdiBitmap { Width = info.Width, Height = info.Height, Planes = 1, BitsPerPixel = 32, Pixels = pixels };
        var brush = new GdiBrush { Style = BS_PATTERN, Pattern = bmp };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }

    [Export]
    public static uint CreateDIBSection(uint hdc, uint pbmi, uint usage, uint ppvBits, uint hSection, uint offset)
    {
        if (!ReadDibHeader(pbmi, out var info) || info.BitCount == 0)
        {
            return 0;
        }

        var dc = hdc != 0 ? GetDc(hdc) : null;
        int stride = DibStrideBytes(info.Width, info.BitCount);
        uint size = (uint)Math.Max(4, stride * info.Height);
        uint bitsPtr = E.Space.Allocate(0, size, true, 0x04, AddressSpace.MEM_PRIVATE, "dibsection");
        if (ppvBits != 0)
        {
            M.Write32(ppvBits, bitsPtr);
        }

        var bmp = new GdiBitmap
        {
            Width = info.Width,
            Height = info.Height,
            Planes = Math.Max((ushort)1, info.Planes),
            BitsPerPixel = info.BitCount,
            IsDibSection = true,
            DibBitsPtr = bitsPtr,
            DibStride = stride,
            DibTopDown = info.TopDown,
            DibCompression = info.Compression,
            MaskR = info.MaskR,
            MaskG = info.MaskG,
            MaskB = info.MaskB,
            DibPalette = ReadDibPalette(dc, pbmi, info, usage),
            OwnsGuestMemory = true,
            DibSectionHandle = hSection,
            DibSectionOffset = offset,
        };
        bmp.Handle = E.Handles.Add(bmp);
        Trace($"CreateDIBSection({info.Width}x{info.Height}x{info.BitCount}) -> 0x{bmp.Handle:X} (bits=0x{bitsPtr:X8})");
        return bmp.Handle;
    }

    [Export]
    public static uint GetDIBColorTable(uint hdc, uint start, uint entries, uint pColors)
    {
        var dc = GetDc(hdc);
        if (dc == null || pColors == 0)
        {
            return 0;
        }

        var pal = dc.Surface.DibPalette;
        if (pal == null)
        {
            return 0;
        }

        uint copied = 0;
        for (uint i = 0; i < entries && start + i < (uint)pal.Length; i++)
        {
            M.Write32(pColors + (i * 4), pal[start + i] & 0x00FFFFFFu);
            copied++;
        }

        return copied;
    }

    [Export]
    public static int GetDIBits(uint hdc, uint hbm, uint start, uint cLines, uint pBits, uint pbmi, uint usage)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || pbmi == 0)
        {
            return 0;
        }

        uint sz = M.Read32(pbmi);
        if (sz < 40)
        {
            return 0;
        }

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
            if (pBits == 0)
            {
                return 1;
            }
        }

        if (!ReadDibHeader(pbmi, out var info))
        {
            return 0;
        }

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
                    M.Write8(palPtr + ((uint)i * 3), (byte)c);
                    M.Write8(palPtr + ((uint)i * 3) + 1, (byte)(c >> 8));
                    M.Write8(palPtr + ((uint)i * 3) + 2, (byte)(c >> 16));
                }
                else
                {
                    M.Write32(palPtr + ((uint)i * 4), c);
                }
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
                        uint pixel = info.Compression == BI_BITFIELDS ? PackBitfields(c, info.MaskR, info.MaskG, info.MaskB) : c;
                        M.Write32(dstRow + ((uint)x * 4), pixel);
                        break;
                    case 24:
                        M.Write8(dstRow + ((uint)x * 3), (byte)c);
                        M.Write8(dstRow + ((uint)x * 3) + 1, (byte)(c >> 8));
                        M.Write8(dstRow + ((uint)x * 3) + 2, (byte)(c >> 16));
                        break;
                    case 16:
                        M.Write16(dstRow + ((uint)x * 2), (ushort)PackBitfields(c, info.MaskR, info.MaskG, info.MaskB));
                        break;
                    case 8:
                        {
                            byte lum = (byte)(((((c >> 16) & 0xFF) * 77) + (((c >> 8) & 0xFF) * 150) + ((c & 0xFF) * 29)) >> 8);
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

    [Export]
    public static uint SetDIBColorTable(uint hdc, uint start, uint entries, uint pColors)
    {
        var dc = GetDc(hdc);
        if (dc == null || pColors == 0 || dc.Surface.BitsPerPixel > 8)
        {
            return 0;
        }

        int max = 1 << dc.Surface.BitsPerPixel;
        dc.Surface.DibPalette ??= new uint[max];
        uint updated = 0;
        for (uint i = 0; i < entries && start + i < (uint)dc.Surface.DibPalette.Length; i++)
        {
            dc.Surface.DibPalette[start + i] = 0xFF000000u | (M.Read32(pColors + (i * 4)) & 0x00FFFFFFu);
            updated++;
        }

        return updated;
    }

    [Export]
    public static int SetDIBits(uint hdc, uint hbm, uint start, uint cLines, uint pBits, uint pbmi, uint usage)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null)
        {
            return 0;
        }

        var pixels = DecodeDibBits(GetDc(hdc), pbmi, pBits, out var info);
        if (pixels == null)
        {
            return 0;
        }

        int w = Math.Min(bmp.Width, info.Width);
        int end = (int)Math.Min((uint)Math.Min(bmp.Height, info.Height), start + cLines);
        int copied = 0;
        for (int line = (int)start; line < end; line++)
        {
            int y = info.TopDown ? line : (info.Height - 1 - line);
            if ((uint)y < (uint)bmp.Height && (uint)y < (uint)info.Height)
            {
                for (int x = 0; x < w; x++)
                {
                    bmp.SetPixelBgra(x, y, pixels[(y * info.Width) + x]);
                }

                copied++;
            }
        }

        return copied;
    }

    [Export]
    public static int SetDIBitsToDevice(
        uint hdc,
        int xDest,
        int yDest,
        uint w,
        uint h,
        int xSrc,
        int ySrc,
        uint startScan,
        uint cLines,
        uint pBits,
        uint pbmi,
        uint colorUse)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        var pixels = DecodeDibBits(dc, pbmi, pBits, out var info);
        if (pixels == null)
        {
            return 0;
        }

        var dp = dc.LpToDp(xDest, yDest);
        int cw = (int)Math.Min(w, (uint)Math.Max(0, info.Width - xSrc));
        int ch = (int)Math.Min(h, (uint)Math.Max(0, info.Height - ySrc));
        for (int py = 0; py < ch; py++)
        {
            for (int px = 0; px < cw; px++)
            {
                int dx = dp.X + px, dy = dp.Y + py;
                if (IsPointVisible(dc, dx, dy))
                {
                    dc.Surface.SetPixelBgra(dx, dy, pixels[((ySrc + py) * info.Width) + (xSrc + px)]);
                }
            }
        }

        return ch;
    }

    [Export]
    public static int StretchDIBits(
        uint hdc,
        int xDest,
        int yDest,
        int destWidth,
        int destHeight,
        int xSrc,
        int ySrc,
        int srcWidth,
        int srcHeight,
        uint pBits,
        uint pbmi,
        uint usage,
        uint rop)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        var pixels = DecodeDibBits(dc, pbmi, pBits, out var info);
        if (pixels == null)
        {
            return 0;
        }

        var tmpBmp = new GdiBitmap { Width = info.Width, Height = info.Height, BitsPerPixel = 32, Pixels = pixels };
        var tmpDc = new GdiDc { IsMemory = true };
        State.InitDcDefaults(tmpDc, tmpBmp);
        var p0 = dc.LpToDp(xDest, yDest);
        var p1 = dc.LpToDp(xDest + destWidth, yDest + destHeight);
        StretchBlitRect(dc, p0.X, p0.Y, p1.X - p0.X, p1.Y - p0.Y, tmpDc, xSrc, ySrc, srcWidth, srcHeight, rop);
        return Math.Abs(srcHeight);
    }
}
