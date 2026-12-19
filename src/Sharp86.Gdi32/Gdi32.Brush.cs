using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: pens and brushes.</summary>
public static partial class Gdi32
{
    private static readonly byte[,] HatchPatterns =
    {
        { 0x00, 0x00, 0x00, 0xFF, 0x00, 0x00, 0x00, 0x00 }, // HS_HORIZONTAL
        { 0x08, 0x08, 0x08, 0x08, 0x08, 0x08, 0x08, 0x08 }, // HS_VERTICAL
        { 0x80, 0x40, 0x20, 0x10, 0x08, 0x04, 0x02, 0x01 }, // HS_FDIAGONAL
        { 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80 }, // HS_BDIAGONAL
        { 0x08, 0x08, 0x08, 0xFF, 0x08, 0x08, 0x08, 0x08 }, // HS_CROSS
        { 0x81, 0x42, 0x24, 0x18, 0x18, 0x24, 0x42, 0x81 }, // HS_DIAGCROSS
    };

    public static bool SampleBrush(GdiDc dc, int x, int y, out uint bgra)
    {
        var b = dc.S.Brush;
        if (b.IsNull)
        {
            bgra = 0;
            return false;
        }

        if (b.Style == BS_PATTERN && b.Pattern != null && b.Pattern.Width > 0 && b.Pattern.Height > 0)
        {
            int px = (((x - dc.S.BrushOrgX) % b.Pattern.Width) + b.Pattern.Width) % b.Pattern.Width;
            int py = (((y - dc.S.BrushOrgY) % b.Pattern.Height) + b.Pattern.Height) % b.Pattern.Height;
            bgra = b.Pattern.GetPixelBgra(px, py);
            if (b.Pattern.BitsPerPixel == 1)
            {
                bgra = (bgra & 0xFFFFFF) == 0 ? ColorRefToBgra(dc.S.TextColor) : ColorRefToBgra(dc.S.BkColor);
            }

            return true;
        }

        if (b.Style == BS_HATCHED && b.Hatch < 6)
        {
            int hx = ((x - dc.S.BrushOrgX) & 7);
            int hy = ((y - dc.S.BrushOrgY) & 7);
            bool bit = (HatchPatterns[b.Hatch, hy] & (0x80 >> hx)) != 0;
            if (!bit)
            {
                if (dc.S.BkMode == TRANSPARENT)
                {
                    bgra = 0;
                    return false;
                }

                bgra = ColorRefToBgra(dc.S.BkColor);
                return true;
            }
        }

        bgra = ColorRefToBgra(dc.ResolveBrushColor());
        return true;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateBrushIndirect(uint pLogBrush)
    {
        if (pLogBrush == 0)
        {
            return 0;
        }

        uint style = M.Read32(pLogBrush);
        uint color = M.Read32(pLogBrush + 4);
        uint hatch = M.Read32(pLogBrush + 8);
        return style switch
        {
            BS_SOLID => CreateSolidBrush(color),
            BS_NULL => State.Stock[NULL_BRUSH],
            BS_HATCHED => CreateHatchBrush((int)hatch, color),
            BS_PATTERN => CreatePatternBrush(hatch),
            BS_DIBPATTERN or BS_DIBPATTERNPT => CreateDIBPatternBrushPt(hatch, color),
            _ => CreateSolidBrush(color),
        };
    }

    [Export]
    public static uint CreateHatchBrush(int hatch, uint color)
    {
        var brush = new GdiBrush { Style = BS_HATCHED, Hatch = (uint)hatch, Color = color & 0x00FFFFFFu };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }

    [Export]
    public static uint CreatePatternBrush(uint hbm)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null)
        {
            return 0;
        }

        var copy = new GdiBitmap { Width = bmp.Width, Height = bmp.Height, Planes = bmp.Planes, BitsPerPixel = bmp.BitsPerPixel };
        var px = copy.EnsurePixels();
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                px[(y * bmp.Width) + x] = bmp.GetPixelBgra(x, y);
            }
        }

        var brush = new GdiBrush { Style = BS_PATTERN, Pattern = copy };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }

    [Export]
    public static uint CreatePen(int style, int width, uint color)
    {
        var pen = new GdiPen { Style = (uint)style, Width = Math.Max(1, width), Color = color & 0x00FFFFFFu };
        pen.Handle = E.Handles.Add(pen);
        return pen.Handle;
    }

    [Export]
    public static uint CreatePenIndirect(uint pLogPen)
    {
        if (pLogPen == 0)
        {
            return 0;
        }

        uint style = M.Read32(pLogPen);
        int width = (int)M.Read32(pLogPen + 4);
        uint color = M.Read32(pLogPen + 12);
        return CreatePen((int)style, width, color);
    }

    [Export]
    public static uint CreateSolidBrush(uint color)
    {
        var brush = new GdiBrush { Style = BS_SOLID, Color = color & 0x00FFFFFFu };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }

    [Export]
    public static uint ExtCreatePen(uint penStyle, uint width, uint pLogBrush, uint styleCount, uint pStyle)
    {
        if (pLogBrush == 0)
        {
            return 0;
        }

        uint lbStyle = M.Read32(pLogBrush);
        uint lbColor = M.Read32(pLogBrush + 4);
        uint lbHatch = M.Read32(pLogBrush + 8);
        var pen = new GdiPen
        {
            Style = penStyle,
            Width = (int)Math.Max(1u, width),
            Color = lbColor & 0x00FFFFFFu,
            IsExt = true,
            BrushStyle = lbStyle,
            Hatch = lbHatch,
        };
        pen.Handle = E.Handles.Add(pen);
        return pen.Handle;
    }
}
