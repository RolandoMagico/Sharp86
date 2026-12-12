using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Stores private data with the surface (accepted, not kept).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "SetPrivateData"), ComMethod("IDirectDrawSurface7", "SetPrivateData")]
public static class IDirectDrawSurface_SetPrivateData
{
    public static uint Call(uint self, uint guid, uint data, uint size, uint flags) => DD_OK;
}
