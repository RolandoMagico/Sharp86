using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Enumerates the DirectDraw devices: the primary display driver (GUID NULL).</summary>
[Dll(Dll)]
public static class DirectDrawEnumerateExW
{
    public static uint Call(uint callback, uint context, uint flags)
    {
        if (callback == 0) return DDERR_INVALIDPARAMS;
        uint desc = E.AllocUtf16("Primary Display Driver");
        uint name = E.AllocUtf16("display");
        try { E.CallGuest(callback, 0, desc, name, context, 0); }
        finally { E.ProcessHeap.Free(desc); E.ProcessHeap.Free(name); }
        return DD_OK;
    }
}
