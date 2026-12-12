using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the palette capabilities.</summary>
[Dll(Dll), ComMethod("IDirectDrawPalette", "GetCaps")]
public static class IDirectDrawPalette_GetCaps
{
    public static uint Call(uint self, uint pCaps)
    {
        if (pCaps != 0) M.Write32(pCaps, Pal(self)?.Caps ?? 0);
        return DD_OK;
    }
}
