using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns a value that changes whenever the surface contents change.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "GetUniquenessValue"), ComMethod("IDirectDrawSurface7", "GetUniquenessValue")]
public static class IDirectDrawSurface_GetUniquenessValue
{
    public static uint Call(uint self, uint pValue)
    {
        if (pValue != 0) M.Write32(pValue, Surf(self)?.Uniqueness ?? 0);
        return DD_OK;
    }
}
