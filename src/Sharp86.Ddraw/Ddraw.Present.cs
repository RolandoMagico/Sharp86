using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: vertical blank, flipping, presenting the primary surface and GDI access.</content>
public static partial class Ddraw
{
    private static long nextVBlank;

    private static bool dirty;
    private static bool hooked;

    /// <summary>Waits for the next vertical blank of a 60 Hz display (keeps frame-paced programs at their speed).</summary>
    public static void WaitVBlank()
    {
        long now = Environment.TickCount64;
        if (nextVBlank <= now)
        {
            nextVBlank = now + 16;
        }
        else
        {
            E.Async.Sleep((uint)(nextVBlank - now));
            nextVBlank += 17;
        }
    }

    public static uint FlipCore(Surface front, uint flags)
    {
        if (front.Next == null || front.ChainFront != front)
        {
            return DDERR_NOTFLIPPABLE;
        }

        // rotate the memory: front <- back1 <- back2 … <- front
        var chain = new List<Surface> { front };
        for (var s = front.Next; s != null && s != front; s = s.Next)
        {
            chain.Add(s);
        }

        uint first = chain[0].Memory;
        for (int i = 0; i < chain.Count - 1; i++)
        {
            chain[i].Memory = chain[i + 1].Memory;
        }

        chain[^1].Memory = first;
        foreach (var s in chain)
        {
            if (s.Dc != 0)
            {
                E.Handles.Close(s.Dc);
                s.Dc = 0;
            }

            s.Uniqueness++;
        }

        MarkDirty();
        if ((flags & DDFLIP_NOVSYNC) == 0)
        {
            WaitVBlank();
        }

        return DD_OK;
    }

    // ------------------------------------------------------------------ presenting the primary surface

    public static void MarkDirty()
    {
        dirty = true;
        if (!hooked)
        {
            hooked = true;
            User32.BeforeScreenshot += Present;
        }

        User32.PumpDisplay(); // show the frame in the host window (at most 60 times per second)
    }

    /// <summary>Copies the primary surface into the cooperative window's off-screen bitmap (converted to 32 bit).</summary>
    public static void Present()
    {
        var dd = Current;
        var p = dd?.Primary;
        if (dd == null || p == null || !dirty)
        {
            return;
        }

        var w = User32.Win(dd.CoopHwnd) ?? User32.Ui.TopLevel.FirstOrDefault(t => t.Visible);
        if (w == null)
        {
            return;
        }

        dirty = false;
        var target = w.Surface;
        var px = target.EnsurePixels();
        int ox = 0, oy = 0;
        if (!dd.Exclusive)
        {
            (ox, oy) = User32.ClientOrigin(w); // windowed: the primary surface is the whole desktop
        }

        uint[] palette = new uint[256];
        if (p.Bpp == 8)
        {
            if (p.Palette != null)
            {
                for (int i = 0; i < 256; i++)
                {
                    uint e = p.Palette.Entries[i];
                    palette[i] = 0xFF000000u | ((e & 0xFF) << 16) | (e & 0xFF00) | ((e >> 16) & 0xFF);
                }
            }
            else
            {
                for (int i = 0; i < 256; i++)
                {
                    palette[i] = 0xFF000000u | (uint)(i * 0x010101);
                }
            }
        }

        int bpp = p.Bpp / 8;
        for (int y = 0; y < target.Height; y++)
        {
            int sy = y + oy;
            if (sy < 0 || sy >= p.Height)
            {
                continue;
            }

            int x0 = Math.Max(0, ox), x1 = Math.Min(p.Width, ox + target.Width);
            if (x1 <= x0)
            {
                continue;
            }

            var row = M.ReadSpan(p.Address(x0, sy), (x1 - x0) * bpp);
            int baseIndex = (y * target.Width) + (x0 - ox);
            if (bpp == 4)
            {
                // the host ignores the alpha byte: a plain copy
                System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(row).CopyTo(px.AsSpan(baseIndex, x1 - x0));
                continue;
            }

            if (bpp == 1)
            {
                var dst = px.AsSpan(baseIndex, x1 - x0);
                for (int i = 0; i < dst.Length; i++)
                {
                    dst[i] = palette[row[i]];
                }

                continue;
            }

            for (int sx = x0; sx < x1; sx++)
            {
                uint v = ReadPixel(row, sx - x0, bpp);
                uint argb = p.Bpp switch
                {
                    8 => palette[v & 0xFF],
                    16 => Rgb565(v),
                    _ => 0xFF000000u | (v & 0xFFFFFF),
                };
                px[(y * target.Width) + (sx - ox)] = argb;
            }
        }
    }

    // ------------------------------------------------------------------ GDI access to surfaces

    /// <summary>IDirectDrawSurface::GetDC: a GDI DC whose bitmap is the surface memory (a DIB section).</summary>
    public static uint SurfaceDc(Surface s)
    {
        if (s.Dc != 0)
        {
            return s.Dc;
        }

        var bmp = new Gdi32.GdiBitmap
        {
            Width = s.Width,
            Height = s.Height,
            BitsPerPixel = (ushort)s.Bpp,
            IsDibSection = true,
            DibBitsPtr = s.Memory,
            DibStride = s.Pitch,
            DibTopDown = true,
            IsStock = true,
            DibCompression = s.Bpp is 16 or 32 ? Gdi32.BI_BITFIELDS : Gdi32.BI_RGB,
            MaskR = s.Bpp == 8 ? 0 : s.MaskR,
            MaskG = s.Bpp == 8 ? 0 : s.MaskG,
            MaskB = s.Bpp == 8 ? 0 : s.MaskB,
        };
        if (s.Bpp == 8)
        {
            var pal = s.Palette ?? s.Owner.Primary?.Palette;
            bmp.DibPalette = new uint[256];
            for (int i = 0; i < 256; i++)
            {
                uint e = pal?.Entries[i] ?? (uint)(i * 0x010101);
                bmp.DibPalette[i] = 0xFF000000u | ((e & 0xFF) << 16) | (e & 0xFF00) | ((e >> 16) & 0xFF);
            }
        }

        bmp.Handle = E.Handles.Add(bmp);
        var dc = new Gdi32.GdiDc();
        Gdi32.State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        s.Dc = dc.Handle;
        return s.Dc;
    }

    public static Gdi32.GdiRect? Rect(uint p) => ReadRectOrNull(p);

    // ------------------------------------------------------------------ private helpers

    /// <summary>Converts an RGB565 pixel to 0xFFRRGGBB (the low bits are filled from the high bits).</summary>
    private static uint Rgb565(uint v)
    {
        uint r = (v >> 11) & 31, g = (v >> 5) & 63, b = v & 31;
        return 0xFF000000u | (((r << 3) | (r >> 2)) << 16) | (((g << 2) | (g >> 4)) << 8) | ((b << 3) | (b >> 2));
    }
}
