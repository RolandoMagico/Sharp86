using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets the maximum mipmap level of detail.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface7", "SetLOD")]
public static class IDirectDrawSurface_SetLOD
{
    public static uint Call(uint self, uint lod) => DD_OK;
}
