using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetObjectA
{
    public static int Call(uint h, int c, uint pv) => GetObjectImpl(h, c, pv, wide: false);

    public static int GetObjectImpl(uint h, int c, uint pv, bool wide)
    {
        var obj = GetObj(h);
        if (obj == null) return 0;
        switch (obj)
        {
            case GdiBitmap bmp:
            {
                int need = bmp.IsDibSection && c >= 84 ? 84 : 24;
                if (pv == 0) return need;
                if (c < 24) return 0;
                M.Write32(pv + 0, 0);
                M.Write32(pv + 4, (uint)bmp.Width);
                M.Write32(pv + 8, (uint)bmp.Height);
                M.Write32(pv + 12, (uint)(bmp.IsDibSection ? bmp.DibStride : bmp.WidthBytes));
                M.Write16(pv + 16, bmp.Planes);
                M.Write16(pv + 18, bmp.BitsPerPixel);
                M.Write32(pv + 20, bmp.DibBitsPtr);
                if (need == 84)
                {
                    M.Write32(pv + 24, 40); // BITMAPINFOHEADER.biSize
                    M.Write32(pv + 28, (uint)bmp.Width);
                    M.Write32(pv + 32, (uint)(bmp.DibTopDown ? -bmp.Height : bmp.Height));
                    M.Write16(pv + 36, 1);
                    M.Write16(pv + 38, bmp.BitsPerPixel);
                    M.Write32(pv + 40, bmp.DibCompression);
                    M.Write32(pv + 44, (uint)(bmp.DibStride * bmp.Height));
                    M.Write32(pv + 48, 0);
                    M.Write32(pv + 52, 0);
                    M.Write32(pv + 56, (uint)(bmp.DibPalette?.Length ?? 0));
                    M.Write32(pv + 60, 0);
                    M.Write32(pv + 64, bmp.MaskR);
                    M.Write32(pv + 68, bmp.MaskG);
                    M.Write32(pv + 72, bmp.MaskB);
                    M.Write32(pv + 76, bmp.DibSectionHandle);
                    M.Write32(pv + 80, bmp.DibSectionOffset);
                }
                return need;
            }
            case GdiPen pen:
                if (pv == 0) return 16;
                if (c < 16) return 0;
                M.Write32(pv + 0, pen.Style);
                M.Write32(pv + 4, (uint)pen.Width);
                M.Write32(pv + 8, 0);
                M.Write32(pv + 12, pen.Color);
                return 16;
            case GdiBrush brush:
                if (pv == 0) return 12;
                if (c < 12) return 0;
                M.Write32(pv + 0, brush.Style);
                M.Write32(pv + 4, brush.Color);
                M.Write32(pv + 8, brush.Hatch);
                return 12;
            case GdiFont font:
            {
                int need = wide ? 92 : 60;
                if (pv == 0) return need;
                if (c < need) return 0;
                WriteLogFont(font, pv, wide);
                return need;
            }
            case GdiPalette pal:
                if (pv == 0) return 2;
                if (c < 2) return 0;
                M.Write16(pv, (ushort)pal.Entries.Length);
                return 2;
            default:
                return 0;
        }
    }
}
