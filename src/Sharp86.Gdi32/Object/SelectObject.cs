using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SelectObject
{
    public static uint Call(uint hdc, uint h)
    {
        var dc = GetDc(hdc);
        var obj = GetObj(h);
        if (dc == null || obj == null) return 0;
        switch (obj)
        {
            case GdiPen pen: { uint old = dc.S.Pen.Handle; dc.S.Pen = pen; return old; }
            case GdiBrush brush: { uint old = dc.S.Brush.Handle; dc.S.Brush = brush; return old; }
            case GdiFont font: { uint old = dc.S.Font.Handle; dc.S.Font = font; return old; }
            case GdiBitmap bmp:
                if (!dc.IsMemory) return 0;
                uint oldBmp = dc.S.Bitmap.Handle;
                dc.S.Bitmap = bmp;
                return oldBmp;
            case GdiRegion rgn:
                dc.S.ClipRegion = rgn.Clone();
                return (uint)dc.S.ClipRegion.Complexity;
            default:
                return 0;
        }
    }
}
