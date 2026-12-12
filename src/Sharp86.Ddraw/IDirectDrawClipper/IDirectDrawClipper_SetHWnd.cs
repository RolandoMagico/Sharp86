using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Makes the clipper follow a window's client area.</summary>
[Dll(Dll), ComMethod("IDirectDrawClipper", "SetHWnd")]
public static class IDirectDrawClipper_SetHWnd
{
    public static uint Call(uint self, uint flags, uint hwnd)
    {
        var c = Clip(self);
        if (c == null) return DDERR_INVALIDOBJECT;
        c.Hwnd = hwnd;
        c.ClipList = null;
        return DD_OK;
    }
}
