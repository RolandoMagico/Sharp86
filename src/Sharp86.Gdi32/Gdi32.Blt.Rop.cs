using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: raster operations and the block transfer core.</summary>
public static partial class Gdi32
{
    public static uint ApplyRop2(int rop2, uint pen, uint dst)
    {
        uint p = pen & 0x00FFFFFFu, d = dst & 0x00FFFFFFu;
        uint r = rop2 switch
        {
            R2_BLACK => 0u,
            R2_NOTMERGEPEN => ~(d | p),
            R2_MASKNOTPEN => d & ~p,
            R2_NOTCOPYPEN => ~p,
            R2_MASKPENNOT => p & ~d,
            R2_NOT => ~d,
            R2_XORPEN => d ^ p,
            R2_NOTMASKPEN => ~(d & p),
            R2_MASKPEN => d & p,
            R2_NOTXORPEN => ~(d ^ p),
            R2_NOP => d,
            R2_MERGENOTPEN => d | ~p,
            R2_COPYPEN => p,
            R2_MERGEPENNOT => p | ~d,
            R2_MERGEPEN => d | p,
            R2_WHITE => 0x00FFFFFFu,
            _ => p,
        };
        return 0xFF000000u | (r & 0x00FFFFFFu);
    }

    /// <summary>
    /// Evaluates any Win32 ternary ROP3 (where (rop >> 16) &amp; 0xFF is the 8-bit truth table over P, S, D).
    /// </summary>
    public static uint ApplyRop3(uint rop, uint pat, uint src, uint dst)
    {
        byte table = (byte)(rop >> 16);
        if (table == 0xCC)
        {
            return src;
        }

        if (table == 0xF0)
        {
            return pat;
        }

        if (table == 0x00)
        {
            return 0xFF000000u;
        }

        if (table == 0xFF)
        {
            return 0xFFFFFFFFu;
        }

        if (table == 0x55)
        {
            return 0xFF000000u | (~dst & 0x00FFFFFFu);
        }

        if (table == 0x5A)
        {
            return 0xFF000000u | ((pat ^ dst) & 0x00FFFFFFu);
        }

        if (table == 0x66)
        {
            return 0xFF000000u | ((src ^ dst) & 0x00FFFFFFu);
        }

        if (table == 0x88)
        {
            return 0xFF000000u | (src & dst & 0x00FFFFFFu);
        }

        if (table == 0xEE)
        {
            return 0xFF000000u | ((src | dst) & 0x00FFFFFFu);
        }

        if (table == 0x33)
        {
            return 0xFF000000u | (~src & 0x00FFFFFFu);
        }

        uint p = pat & 0x00FFFFFFu, s = src & 0x00FFFFFFu, d = dst & 0x00FFFFFFu;
        uint res = 0;
        if ((table & 0x01) != 0)
        {
            res |= ~p & ~s & ~d;
        }

        if ((table & 0x02) != 0)
        {
            res |= ~p & ~s & d;
        }

        if ((table & 0x04) != 0)
        {
            res |= ~p & s & ~d;
        }

        if ((table & 0x08) != 0)
        {
            res |= ~p & s & d;
        }

        if ((table & 0x10) != 0)
        {
            res |= p & ~s & ~d;
        }

        if ((table & 0x20) != 0)
        {
            res |= p & ~s & d;
        }

        if ((table & 0x40) != 0)
        {
            res |= p & s & ~d;
        }

        if ((table & 0x80) != 0)
        {
            res |= p & s & d;
        }

        return 0xFF000000u | (res & 0x00FFFFFFu);
    }

    // ------------------------------------------------------------------ Blitting

    public static void StretchBlitRect(
        GdiDc dst,
        int dx,
        int dy,
        int dw,
        int dh,
        GdiDc? src,
        int sx,
        int sy,
        int sw,
        int sh,
        uint rop)
    {
        if (dw == 0 || dh == 0)
        {
            return;
        }

        bool flipX = dw < 0, flipY = dh < 0;
        if (dw < 0)
        {
            dx += dw;
            dw = -dw;
        }

        if (dh < 0)
        {
            dy += dh;
            dh = -dh;
        }

        if (sw < 0)
        {
            sx += sw;
            sw = -sw;
            flipX = !flipX;
        }

        if (sh < 0)
        {
            sy += sh;
            sh = -sh;
            flipY = !flipY;
        }

        bool monoToColor = src != null && src.Surface.BitsPerPixel == 1 && dst.Surface.BitsPerPixel > 1;
        bool colorToMono = src != null && src.Surface.BitsPerPixel > 1 && dst.Surface.BitsPerPixel == 1;
        uint dstText = ColorRefToBgra(dst.S.TextColor);
        uint dstBk = ColorRefToBgra(dst.S.BkColor);
        uint srcBk = src != null ? ColorRefToBgra(src.S.BkColor) : 0xFFFFFFFFu;

        // Snapshot source region when src and dst share the same bitmap to handle overlapping blits cleanly
        uint[]? srcCopy = null;
        if (src != null && ReferenceEquals(src.Surface, dst.Surface) && sw > 0 && sh > 0)
        {
            srcCopy = new uint[sw * sh];
            for (int ry = 0; ry < sh; ry++)
            {
                for (int rx = 0; rx < sw; rx++)
                {
                    srcCopy[(ry * sw) + rx] = src.Surface.GetPixelBgra(sx + rx, sy + ry);
                }
            }
        }

        uint ReadSrcPixel(int ix, int iy)
        {
            uint c = srcCopy != null
                ? ((uint)ix < (uint)sw && (uint)iy < (uint)sh ? srcCopy[(iy * sw) + ix] : 0u)
                : src!.Surface.GetPixelBgra(sx + ix, sy + iy);
            if (monoToColor)
            {
                return (c & 0xFFFFFF) == 0 ? dstText : dstBk;
            }

            if (colorToMono)
            {
                return (c & 0xFFFFFF) == (srcBk & 0xFFFFFF) ? 0xFFFFFFFFu : 0xFF000000u;
            }

            return c;
        }

        for (int py = 0; py < dh; py++)
        {
            int y = dy + py;
            if ((uint)y >= (uint)dst.Surface.Height)
            {
                continue;
            }

            int syIdx = src != null && sh > 0 ? (flipY ? (dh - 1 - py) : py) * sh / dh : 0;
            for (int px = 0; px < dw; px++)
            {
                int x = dx + px;
                if (!IsPointVisible(dst, x, y))
                {
                    continue;
                }

                uint s = 0;
                if (src != null && sw > 0 && sh > 0)
                {
                    int sxIdx = (flipX ? (dw - 1 - px) : px) * sw / dw;
                    s = ReadSrcPixel(sxIdx, syIdx);
                }

                uint p = SampleBrush(dst, x, y, out uint pb) ? pb : 0xFFFFFFFFu;
                uint d = dst.Surface.GetPixelBgra(x, y);
                dst.Surface.SetPixelBgra(x, y, ApplyRop3(rop, p, s, d));
            }
        }
    }
}
