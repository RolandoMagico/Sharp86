using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the current display mode.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetDisplayMode"), ComMethod("IDirectDraw2", "GetDisplayMode"), ComMethod("IDirectDraw4", "GetDisplayMode"), ComMethod("IDirectDraw7", "GetDisplayMode")]
public static class IDirectDraw_GetDisplayMode
{
    public static uint Call(uint self, uint desc)
    {
        if (desc == 0) return DDERR_INVALIDPARAMS;
        WriteModeDesc(desc, M.Read32(desc) >= 124, U32.ScreenWidth, U32.ScreenHeight, U32.ScreenBpp);
        return DD_OK;
    }
}
