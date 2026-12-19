using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: IDirectDrawSurface: blitting, flipping and overlays.</content>
public static partial class Ddraw
{
    /// <summary>
    /// Blt and BltFast: copies (with nearest-neighbour stretching) or fills a rectangle, honouring source and
    /// destination colour keys and the destination's clipper. Source and destination may overlap.
    /// </summary>
    public static uint BltCore(Surface dst, Gdi32.GdiRect? dstRectArg, Surface? src, Gdi32.GdiRect? srcRectArg, uint flags, uint fx, bool fast)
    {
        var dr = dstRectArg ?? FullRect(dst);
        int bpp = dst.Bpp / 8;
        bool fill = (flags & DDBLT_COLORFILL) != 0 && !fast;
        if (!fill && src == null)
        {
            return (flags & (DDBLT_ROP | DDBLT_DDFX)) != 0 ? DD_OK : DDERR_INVALIDPARAMS;
        }

        if (!fill && src!.Bpp != dst.Bpp)
        {
            return DDERR_INVALIDPIXELFORMAT;
        }

        var sr = fill ? dr : srcRectArg ?? FullRect(src!);
        if (dr.IsEmpty || sr.IsEmpty)
        {
            return DD_OK;
        }

        // colour keys
        bool srcKey = !fill && (fast ? (flags & DDBLTFAST_SRCCOLORKEY) != 0 : (flags & (DDBLT_KEYSRC | DDBLT_KEYSRCOVERRIDE)) != 0);
        bool dstKey = fast ? (flags & DDBLTFAST_DESTCOLORKEY) != 0 : (flags & (DDBLT_KEYDEST | DDBLT_KEYDESTOVERRIDE)) != 0;
        uint skLow = 0, skHigh = 0, dkLow = 0, dkHigh = 0;
        if (srcKey)
        {
            if (!fast && (flags & DDBLT_KEYSRCOVERRIDE) != 0 && fx != 0)
            {
                skLow = M.Read32(fx + 92);
                skHigh = M.Read32(fx + 96);
            }
            else if (src!.HasSrcKey)
            {
                skLow = src.SrcKeyLow;
                skHigh = src.SrcKeyHigh;
            }
            else
            {
                srcKey = false;
            }

            if (skHigh < skLow)
            {
                skHigh = skLow;
            }
        }

        if (dstKey)
        {
            if (!fast && (flags & DDBLT_KEYDESTOVERRIDE) != 0 && fx != 0)
            {
                dkLow = M.Read32(fx + 84);
                dkHigh = M.Read32(fx + 88);
            }
            else if (dst.HasDestKey)
            {
                dkLow = dst.DestKeyLow;
                dkHigh = dst.DestKeyHigh;
            }
            else
            {
                dstKey = false;
            }

            if (dkHigh < dkLow)
            {
                dkHigh = dkLow;
            }
        }

        uint fillColor = fill && fx != 0 ? M.Read32(fx + 80) : 0;

        // clip the destination against the surface and the clipper; the source follows proportionally
        var clips = fast ? null : ClipRects(dst);
        var targets = clips ?? [FullRect(dst)];
        var srcPixels = fill ? null : ReadArea(src!, sr);
        foreach (var clip in targets)
        {
            var c = dr.Intersect(clip).Intersect(FullRect(dst));
            if (c.IsEmpty)
            {
                continue;
            }

            for (int y = c.Top; y < c.Bottom; y++)
            {
                uint rowAddr = dst.Address(c.Left, y);
                int n = c.Right - c.Left;
                byte[] row = M.ReadBytes(rowAddr, n * bpp);
                int sy = fill ? 0 : (int)((long)(y - dr.Top) * sr.Height / dr.Height);
                for (int i = 0; i < n; i++)
                {
                    int x = c.Left + i;
                    uint v;
                    if (fill)
                    {
                        v = fillColor;
                    }
                    else
                    {
                        int sx = (int)((long)(x - dr.Left) * sr.Width / dr.Width);
                        v = srcPixels![(sy * sr.Width) + sx];
                        if (srcKey && v >= skLow && v <= skHigh)
                        {
                            continue;
                        }
                    }

                    if (dstKey)
                    {
                        uint d = ReadPixel(row, i, bpp);
                        if (d < dkLow || d > dkHigh)
                        {
                            continue;
                        }
                    }

                    WritePixel(row, i, bpp, v);
                }

                M.Write(rowAddr, row);
            }
        }

        if (dst.IsVisible)
        {
            MarkDirty();
        }

        return DD_OK;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Marks an overlay rectangle as changed (overlays are not supported).</summary>
    [ComMethod("IDirectDrawSurface", "AddOverlayDirtyRect")]
    [ComMethod("IDirectDrawSurface2", "AddOverlayDirtyRect")]
    [ComMethod("IDirectDrawSurface3", "AddOverlayDirtyRect")]
    [ComMethod("IDirectDrawSurface4", "AddOverlayDirtyRect")]
    [ComMethod("IDirectDrawSurface7", "AddOverlayDirtyRect")]
    public static uint IDirectDrawSurface_AddOverlayDirtyRect(uint self, uint rect) => DDERR_UNSUPPORTED;

    /// <summary>Copies (stretching if needed) or fills a rectangle; honours colour keys and the clipper.</summary>
    [ComMethod("IDirectDrawSurface", "Blt")]
    [ComMethod("IDirectDrawSurface2", "Blt")]
    [ComMethod("IDirectDrawSurface3", "Blt")]
    [ComMethod("IDirectDrawSurface4", "Blt")]
    [ComMethod("IDirectDrawSurface7", "Blt")]
    public static uint IDirectDrawSurface_Blt(uint self, uint destRect, uint src, uint srcRect, uint flags, uint fx)
    {
        var d = Surf(self);
        if (d == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        return BltCore(d, Rect(destRect), src != 0 ? Surf(src) : null, Rect(srcRect), flags, fx, fast: false);
    }

    /// <summary>Performs several blits (not supported by DirectDraw either).</summary>
    [ComMethod("IDirectDrawSurface", "BltBatch")]
    [ComMethod("IDirectDrawSurface2", "BltBatch")]
    [ComMethod("IDirectDrawSurface3", "BltBatch")]
    [ComMethod("IDirectDrawSurface4", "BltBatch")]
    [ComMethod("IDirectDrawSurface7", "BltBatch")]
    public static uint IDirectDrawSurface_BltBatch(uint self, uint batch, uint count, uint flags) => DDERR_UNSUPPORTED;

    /// <summary>Copies a rectangle without stretching or clipping (optionally with a colour key).</summary>
    [ComMethod("IDirectDrawSurface", "BltFast")]
    [ComMethod("IDirectDrawSurface2", "BltFast")]
    [ComMethod("IDirectDrawSurface3", "BltFast")]
    [ComMethod("IDirectDrawSurface4", "BltFast")]
    [ComMethod("IDirectDrawSurface7", "BltFast")]
    public static uint IDirectDrawSurface_BltFast(uint self, uint x, uint y, uint src, uint srcRect, uint trans)
    {
        var d = Surf(self);
        var s = Surf(src);
        if (d == null || s == null)
        {
            return DDERR_INVALIDPARAMS;
        }

        var sr = Rect(srcRect) ?? new Gdi32.GdiRect(0, 0, s.Width, s.Height);
        var dr = new Gdi32.GdiRect((int)x, (int)y, (int)x + sr.Width, (int)y + sr.Height);
        return BltCore(d, dr, s, sr, trans, 0, fast: true);
    }

    /// <summary>Enumerates overlays (none).</summary>
    [ComMethod("IDirectDrawSurface", "EnumOverlayZOrders")]
    [ComMethod("IDirectDrawSurface2", "EnumOverlayZOrders")]
    [ComMethod("IDirectDrawSurface3", "EnumOverlayZOrders")]
    [ComMethod("IDirectDrawSurface4", "EnumOverlayZOrders")]
    [ComMethod("IDirectDrawSurface7", "EnumOverlayZOrders")]
    public static uint IDirectDrawSurface_EnumOverlayZOrders(uint self, uint flags, uint context, uint callback) => DD_OK;

    /// <summary>Shows the next back buffer (rotates the flipping chain) and waits for the vertical blank.</summary>
    [ComMethod("IDirectDrawSurface", "Flip")]
    [ComMethod("IDirectDrawSurface2", "Flip")]
    [ComMethod("IDirectDrawSurface3", "Flip")]
    [ComMethod("IDirectDrawSurface4", "Flip")]
    [ComMethod("IDirectDrawSurface7", "Flip")]
    public static uint IDirectDrawSurface_Flip(uint self, uint target, uint flags) => Surf(self) is { } s ? FlipCore(s, flags) : DDERR_INVALIDOBJECT;

    /// <summary>Reports whether a blit is possible / finished (always).</summary>
    [ComMethod("IDirectDrawSurface", "GetBltStatus")]
    [ComMethod("IDirectDrawSurface2", "GetBltStatus")]
    [ComMethod("IDirectDrawSurface3", "GetBltStatus")]
    [ComMethod("IDirectDrawSurface4", "GetBltStatus")]
    [ComMethod("IDirectDrawSurface7", "GetBltStatus")]
    public static uint IDirectDrawSurface_GetBltStatus(uint self, uint flags) => DD_OK;

    /// <summary>Reports whether a flip is possible / finished (always).</summary>
    [ComMethod("IDirectDrawSurface", "GetFlipStatus")]
    [ComMethod("IDirectDrawSurface2", "GetFlipStatus")]
    [ComMethod("IDirectDrawSurface3", "GetFlipStatus")]
    [ComMethod("IDirectDrawSurface4", "GetFlipStatus")]
    [ComMethod("IDirectDrawSurface7", "GetFlipStatus")]
    public static uint IDirectDrawSurface_GetFlipStatus(uint self, uint flags) => DD_OK;

    /// <summary>Returns the position of an overlay (overlays are not supported).</summary>
    [ComMethod("IDirectDrawSurface", "GetOverlayPosition")]
    [ComMethod("IDirectDrawSurface2", "GetOverlayPosition")]
    [ComMethod("IDirectDrawSurface3", "GetOverlayPosition")]
    [ComMethod("IDirectDrawSurface4", "GetOverlayPosition")]
    [ComMethod("IDirectDrawSurface7", "GetOverlayPosition")]
    public static uint IDirectDrawSurface_GetOverlayPosition(uint self, uint pX, uint pY) => DDERR_UNSUPPORTED;

    /// <summary>Moves an overlay (overlays are not supported).</summary>
    [ComMethod("IDirectDrawSurface", "SetOverlayPosition")]
    [ComMethod("IDirectDrawSurface2", "SetOverlayPosition")]
    [ComMethod("IDirectDrawSurface3", "SetOverlayPosition")]
    [ComMethod("IDirectDrawSurface4", "SetOverlayPosition")]
    [ComMethod("IDirectDrawSurface7", "SetOverlayPosition")]
    public static uint IDirectDrawSurface_SetOverlayPosition(uint self, uint x, uint y) => DDERR_UNSUPPORTED;

    /// <summary>Positions an overlay (overlays are not supported).</summary>
    [ComMethod("IDirectDrawSurface", "UpdateOverlay")]
    [ComMethod("IDirectDrawSurface2", "UpdateOverlay")]
    [ComMethod("IDirectDrawSurface3", "UpdateOverlay")]
    [ComMethod("IDirectDrawSurface4", "UpdateOverlay")]
    [ComMethod("IDirectDrawSurface7", "UpdateOverlay")]
    public static uint IDirectDrawSurface_UpdateOverlay(uint self, uint srcRect, uint dest, uint destRect, uint flags, uint fx) => DDERR_UNSUPPORTED;

    /// <summary>Redraws overlays (not supported).</summary>
    [ComMethod("IDirectDrawSurface", "UpdateOverlayDisplay")]
    [ComMethod("IDirectDrawSurface2", "UpdateOverlayDisplay")]
    [ComMethod("IDirectDrawSurface3", "UpdateOverlayDisplay")]
    [ComMethod("IDirectDrawSurface4", "UpdateOverlayDisplay")]
    [ComMethod("IDirectDrawSurface7", "UpdateOverlayDisplay")]
    public static uint IDirectDrawSurface_UpdateOverlayDisplay(uint self, uint flags) => DDERR_UNSUPPORTED;

    /// <summary>Changes the z-order of an overlay (not supported).</summary>
    [ComMethod("IDirectDrawSurface", "UpdateOverlayZOrder")]
    [ComMethod("IDirectDrawSurface2", "UpdateOverlayZOrder")]
    [ComMethod("IDirectDrawSurface3", "UpdateOverlayZOrder")]
    [ComMethod("IDirectDrawSurface4", "UpdateOverlayZOrder")]
    [ComMethod("IDirectDrawSurface7", "UpdateOverlayZOrder")]
    public static uint IDirectDrawSurface_UpdateOverlayZOrder(uint self, uint flags, uint reference) => DDERR_UNSUPPORTED;

    // ------------------------------------------------------------------ private helpers

    private static Gdi32.GdiRect FullRect(Surface s) => new(0, 0, s.Width, s.Height);

    private static Gdi32.GdiRect? ReadRectOrNull(uint p) => p == 0 ? null : Gdi32.ReadRect(p);

    /// <summary>The window rectangles (in surface coordinates) a clipper allows, or null for "no clipping".</summary>
    private static Gdi32.GdiRect[]? ClipRects(Surface dst)
    {
        var c = dst.Clipper;
        if (c == null)
        {
            return null;
        }

        if (c.ClipList != null)
        {
            return c.ClipList;
        }

        if (c.Hwnd != 0 && User32.Win(c.Hwnd) is { } w)
        {
            var (x, y) = User32.ClientOrigin(w);
            return [new Gdi32.GdiRect(x, y, x + w.ClientWidth, y + w.ClientHeight)];
        }

        return null;
    }

    private static uint ReadPixel(ReadOnlySpan<byte> row, int x, int bytesPP) => bytesPP switch
    {
        1 => row[x],
        2 => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(row[(x * 2)..]),
        3 => (uint)(row[x * 3] | (row[(x * 3) + 1] << 8) | (row[(x * 3) + 2] << 16)),
        _ => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(row[(x * 4)..]),
    };

    private static void WritePixel(byte[] row, int x, int bytesPP, uint v)
    {
        switch (bytesPP)
        {
            case 1: row[x] = (byte)v; break;
            case 2: BitConverter.TryWriteBytes(row.AsSpan(x * 2), (ushort)v); break;
            case 3: row[x * 3] = (byte)v; row[(x * 3) + 1] = (byte)(v >> 8); row[(x * 3) + 2] = (byte)(v >> 16); break;
            default: BitConverter.TryWriteBytes(row.AsSpan(x * 4), v); break;
        }
    }

    /// <summary>Reads a rectangle of pixel values (clamped to the surface) into an array.</summary>
    private static uint[] ReadArea(Surface s, Gdi32.GdiRect r)
    {
        int bpp = s.Bpp / 8;
        var result = new uint[r.Width * r.Height];
        for (int y = 0; y < r.Height; y++)
        {
            int sy = Math.Clamp(r.Top + y, 0, s.Height - 1);
            int x0 = Math.Clamp(r.Left, 0, s.Width), x1 = Math.Clamp(r.Right, 0, s.Width);
            if (x1 <= x0)
            {
                continue;
            }

            byte[] row = M.ReadBytes(s.Address(x0, sy), (x1 - x0) * bpp);
            for (int x = 0; x < r.Width; x++)
            {
                int sx = Math.Clamp(r.Left + x, x0, x1 - 1) - x0;
                result[(y * r.Width) + x] = ReadPixel(row, sx, bpp);
            }
        }

        return result;
    }
}
