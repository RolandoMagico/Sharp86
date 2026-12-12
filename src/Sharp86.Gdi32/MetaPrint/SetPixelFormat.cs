using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetPixelFormat
{
    public static bool Call(uint hdc, int format, uint ppfd)
    {
        var dc = GetDc(hdc);
        if (dc == null || format <= 0) return false;
        dc.PixelFormat = format;
        return true;
    }
}
