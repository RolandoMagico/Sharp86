using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCurrentObject
{
    public static uint Call(uint hdc, uint type)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        return type switch
        {
            OBJ_PEN or OBJ_EXTPEN => dc.S.Pen.Handle,
            OBJ_BRUSH => dc.S.Brush.Handle,
            OBJ_PAL => dc.S.Palette.Handle,
            OBJ_FONT => dc.S.Font.Handle,
            OBJ_BITMAP => dc.S.Bitmap.Handle,
            _ => 0,
        };
    }
}
