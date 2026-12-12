using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns a pointer to the surface memory (it stays valid; the surface lives in guest memory).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Lock"), ComMethod("IDirectDrawSurface2", "Lock"), ComMethod("IDirectDrawSurface3", "Lock"), ComMethod("IDirectDrawSurface4", "Lock"), ComMethod("IDirectDrawSurface7", "Lock")]
public static class IDirectDrawSurface_Lock
{
    public static uint Call(uint self, uint rect, uint desc, uint flags, uint hEvent)
    {
        var s = Surf(self);
        if (s == null || desc == 0) return DDERR_INVALIDPARAMS;
        var r = Rect(rect);
        uint ptr = r is { } rr ? s.Address(rr.Left, rr.Top) : s.Memory;
        WriteDesc(desc, s, ptr);
        s.LockCount++;
        return DD_OK;
    }
}
