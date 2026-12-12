using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns private data of the surface (none).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "GetPrivateData"), ComMethod("IDirectDrawSurface7", "GetPrivateData")]
public static class IDirectDrawSurface_GetPrivateData
{
    public static uint Call(uint self, uint guid, uint buf, uint pSize) => DDERR_NOTFOUND;
}
