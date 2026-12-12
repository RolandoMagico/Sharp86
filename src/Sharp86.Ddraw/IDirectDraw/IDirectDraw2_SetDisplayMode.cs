using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Changes the display mode (IDirectDraw2 and later: with refresh rate and flags).</summary>
[Dll(Dll), ComMethod("IDirectDraw2", "SetDisplayMode"), ComMethod("IDirectDraw4", "SetDisplayMode"), ComMethod("IDirectDraw7", "SetDisplayMode")]
public static class IDirectDraw2_SetDisplayMode
{
    public static uint Call(uint self, uint width, uint height, uint bpp, uint refreshRate, uint flags)
    {
        var dd = Draw(self);
        if (dd == null) return DDERR_INVALIDOBJECT;
        if (!U32.IsSupportedMode((int)width, (int)height, (int)bpp)) return DDERR_INVALIDMODE;
        U32.SetScreenMode((int)width, (int)height, (int)bpp);
        dd.ModeChanged = true;
        Trace($"SetDisplayMode({width}x{height}x{bpp})");
        if (dd.Exclusive && U32.Win(dd.CoopHwnd) is { } w && !w.IsChildWindow)
            U32.SetWindowPosCore(w, U32.HWND_TOP, 0, 0, (int)width, (int)height, U32.SWP_NOACTIVATE);
        return DD_OK;
    }
}
