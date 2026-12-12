using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Restores lost surface memory (it is never lost).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Restore"), ComMethod("IDirectDrawSurface2", "Restore"), ComMethod("IDirectDrawSurface3", "Restore"), ComMethod("IDirectDrawSurface4", "Restore"), ComMethod("IDirectDrawSurface7", "Restore")]
public static class IDirectDrawSurface_Restore
{
    public static uint Call(uint self) => DD_OK;
}
