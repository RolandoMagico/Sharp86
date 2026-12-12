using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the maximum mipmap level of detail.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface7", "GetLOD")]
public static class IDirectDrawSurface_GetLOD
{
    public static uint Call(uint self, uint pLod)
    {
        if (pLod != 0) M.Write32(pLod, 0);
        return DD_OK;
    }
}
