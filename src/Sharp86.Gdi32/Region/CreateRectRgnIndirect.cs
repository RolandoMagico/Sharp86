using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateRectRgnIndirect
{
    public static uint Call(uint pRect)
    {
        if (pRect == 0) return 0;
        var r = ReadRect(pRect);
        return CreateRectRgn.Call(r.Left, r.Top, r.Right, r.Bottom);
    }
}
