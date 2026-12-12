using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets normal (windowed) or exclusive fullscreen mode for a window.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "SetCooperativeLevel"), ComMethod("IDirectDraw2", "SetCooperativeLevel"), ComMethod("IDirectDraw4", "SetCooperativeLevel"), ComMethod("IDirectDraw7", "SetCooperativeLevel")]
public static class IDirectDraw_SetCooperativeLevel
{
    public static uint Call(uint self, uint hwnd, uint flags)
    {
        var dd = Draw(self);
        if (dd == null) return DDERR_INVALIDOBJECT;
        if ((flags & DDSCL_EXCLUSIVE) != 0 && (flags & DDSCL_FULLSCREEN) == 0) return DDERR_INVALIDPARAMS;
        if (U32.Win(dd.CoopHwnd) is { } old) old.ExclusiveFullscreen = false;
        dd.CoopHwnd = hwnd;
        if (U32.Win(hwnd) is { } cw) cw.ExclusiveFullscreen = (flags & DDSCL_EXCLUSIVE) != 0;
        dd.CoopFlags = flags;
        Trace($"SetCooperativeLevel(0x{hwnd:X}, {((flags & DDSCL_EXCLUSIVE) != 0 ? "exclusive fullscreen" : "normal")})");
        if ((flags & DDSCL_FULLSCREEN) != 0 && U32.Win(hwnd) is { } w && !w.IsChildWindow)
            U32.SetWindowPosCore(w, U32.HWND_TOP, 0, 0, U32.ScreenWidth, U32.ScreenHeight, U32.SWP_NOACTIVATE);
        return DD_OK;
    }
}
