using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns an attached surface with the given capabilities (the back buffer of a flipping chain).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetAttachedSurface"), ComMethod("IDirectDrawSurface2", "GetAttachedSurface"), ComMethod("IDirectDrawSurface3", "GetAttachedSurface"), ComMethod("IDirectDrawSurface4", "GetAttachedSurface"), ComMethod("IDirectDrawSurface7", "GetAttachedSurface")]
public static class IDirectDrawSurface_GetAttachedSurface
{
    public static uint Call(uint self, uint caps, uint ppSurface)
    {
        var s = Surf(self);
        if (s == null || caps == 0 || ppSurface == 0) return DDERR_INVALIDPARAMS;
        M.Write32(ppSurface, 0);
        uint want = M.Read32(caps);
        Surface? found = null;
        if (s.Next != null && s.Next != s.ChainFront && ((s.Next.Caps & want) == want || (want & DDSCAPS_BACKBUFFER) != 0)) found = s.Next;
        found ??= s.Attached.FirstOrDefault(a => (a.Caps & want) == want);
        if (found == null) return DDERR_NOTFOUND;
        M.Write32(ppSurface, Expose(found, VersionOf(self)));
        return DD_OK;
    }
}
