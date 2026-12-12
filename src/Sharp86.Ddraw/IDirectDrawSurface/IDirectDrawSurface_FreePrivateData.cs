using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Frees private data of the surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "FreePrivateData"), ComMethod("IDirectDrawSurface7", "FreePrivateData")]
public static class IDirectDrawSurface_FreePrivateData
{
    public static uint Call(uint self, uint guid) => DD_OK;
}
