using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the texture management priority.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface7", "GetPriority")]
public static class IDirectDrawSurface_GetPriority
{
    public static uint Call(uint self, uint pPriority)
    {
        if (pPriority != 0) M.Write32(pPriority, 0);
        return DD_OK;
    }
}
