using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateMetaFileW
{
    public static uint Call(uint pszFile)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc { IsMeta = true, MetaFilePath = pszFile != 0 ? U(pszFile) : null };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }
}
