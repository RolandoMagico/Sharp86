using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetBoundsRect
{
    public static uint Call(uint hdc, uint pRect, uint flags)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        uint prev = dc.BoundsFlags;
        if ((flags & 0x8000) != 0) dc.BoundsRect = new(0, 0, 0, 0); // DCB_RESET
        if (pRect != 0 && (flags & 0x0001) != 0) dc.BoundsRect = ReadRect(pRect);
        dc.BoundsFlags = flags & 0xFFFF;
        return prev;
    }
}
