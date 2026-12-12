using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the window the clipper follows.</summary>
[Dll(Dll), ComMethod("IDirectDrawClipper", "GetHWnd")]
public static class IDirectDrawClipper_GetHWnd
{
    public static uint Call(uint self, uint pHwnd)
    {
        if (pHwnd != 0) M.Write32(pHwnd, Clip(self)?.Hwnd ?? 0);
        return DD_OK;
    }
}
