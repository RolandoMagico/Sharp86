using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetBoundsRect
{
    public static uint Call(uint hdc, uint pRect, uint flags)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        if (pRect != 0) WriteRect(pRect, dc.BoundsRect);
        if ((flags & 0x8000) != 0) dc.BoundsRect = new(0, 0, 0, 0);
        return dc.BoundsRect.IsEmpty ? 1u : 2u; // DCB_RESET / DCB_SET
    }
}
