using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Checks whether the surface memory was lost (never).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "IsLost"), ComMethod("IDirectDrawSurface2", "IsLost"), ComMethod("IDirectDrawSurface3", "IsLost"), ComMethod("IDirectDrawSurface4", "IsLost"), ComMethod("IDirectDrawSurface7", "IsLost")]
public static class IDirectDrawSurface_IsLost
{
    public static uint Call(uint self) => DD_OK;
}
