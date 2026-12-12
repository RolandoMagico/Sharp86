using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Calls a callback for every attached surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "EnumAttachedSurfaces"), ComMethod("IDirectDrawSurface2", "EnumAttachedSurfaces"), ComMethod("IDirectDrawSurface3", "EnumAttachedSurfaces"), ComMethod("IDirectDrawSurface4", "EnumAttachedSurfaces"), ComMethod("IDirectDrawSurface7", "EnumAttachedSurfaces")]
public static class IDirectDrawSurface_EnumAttachedSurfaces
{
    public static uint Call(uint self, uint context, uint callback)
    {
        var s = Surf(self);
        if (s == null || callback == 0) return DDERR_INVALIDPARAMS;
        var list = new List<Surface>(s.Attached);
        if (s.Next != null && s.Next != s.ChainFront) list.Insert(0, s.Next);
        uint desc = E.ProcessHeap.Alloc(124, true);
        try
        {
            foreach (var a in list)
            {
                M.Write32(desc, VersionOf(self) >= 4 ? 124u : 108u);
                WriteDesc(desc, a);
                if (E.CallGuest(callback, Expose(a, VersionOf(self)), desc, context) == 0) break;
            }
        }
        finally { E.ProcessHeap.Free(desc); }
        return DD_OK;
    }
}
