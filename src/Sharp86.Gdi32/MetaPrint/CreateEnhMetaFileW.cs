using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateEnhMetaFileW
{
    public static uint Call(uint hdc, uint lpFilename, uint lprc, uint lpDesc)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc
        {
            IsEnhMeta = true,
            MetaFilePath = lpFilename != 0 ? U(lpFilename) : null,
            MetaBounds = lprc != 0 ? ReadRect(lprc) : new(0, 0, ScreenWidth * 100, ScreenHeight * 100),
        };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }
}
