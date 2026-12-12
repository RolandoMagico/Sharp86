using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets the texture management priority.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface7", "SetPriority")]
public static class IDirectDrawSurface_SetPriority
{
    public static uint Call(uint self, uint priority) => DD_OK;
}
