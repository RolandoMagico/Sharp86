using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Creates a clipper.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "CreateClipper"), ComMethod("IDirectDraw2", "CreateClipper"), ComMethod("IDirectDraw4", "CreateClipper"), ComMethod("IDirectDraw7", "CreateClipper")]
public static class IDirectDraw_CreateClipper
{
    public static uint Call(uint self, uint flags, uint ppClipper, uint outer)
    {
        if (ppClipper == 0) return DDERR_INVALIDPARAMS;
        if (outer != 0) return DDERR_NOAGGREGATION;
        M.Write32(ppClipper, E.Com.Expose(new Clipper(), "IDirectDrawClipper"));
        return DD_OK;
    }
}
