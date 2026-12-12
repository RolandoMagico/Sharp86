using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateDCA
{
    public static uint Call(uint pDriver, uint pDevice, uint pOutput, uint pInitData)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc();
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        Trace($"CreateDCA(\"{A(pDriver)}\", \"{A(pDevice)}\") -> 0x{dc.Handle:X}");
        return dc.Handle;
    }
}
