using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Creates a clipper that is not bound to a DirectDraw object.</summary>
[Dll(Dll)]
public static class DirectDrawCreateClipper
{
    public static uint Call(uint flags, uint ppClipper, uint outer)
    {
        if (ppClipper == 0) return DDERR_INVALIDPARAMS;
        DefineInterfaces();
        M.Write32(ppClipper, E.Com.Expose(new Clipper(), "IDirectDrawClipper"));
        return DD_OK;
    }
}
