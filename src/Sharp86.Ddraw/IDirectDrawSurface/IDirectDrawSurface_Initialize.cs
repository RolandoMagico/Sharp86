using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Initializes a surface (already initialized).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Initialize"), ComMethod("IDirectDrawSurface2", "Initialize"), ComMethod("IDirectDrawSurface3", "Initialize"), ComMethod("IDirectDrawSurface4", "Initialize"), ComMethod("IDirectDrawSurface7", "Initialize")]
public static class IDirectDrawSurface_Initialize
{
    public static uint Call(uint self, uint dd, uint desc) => DDERR_ALREADYINITIALIZED;
}
