using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Creates a DirectDraw 7 object (IDirectDraw7).</summary>
[Dll(Dll)]
public static class DirectDrawCreateEx
{
    public static uint Call(uint guid, uint ppDD, uint iid, uint outer)
    {
        if (iid == 0 || ComRegistry.ReadGuid(iid) != IDirectDraw7.Iid) return DDERR_INVALIDPARAMS;
        return CreateDirectDraw(guid, ppDD, outer, "IDirectDraw7");
    }
}
