using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Restores lost surfaces (surfaces are never lost).</summary>
[Dll(Dll), ComMethod("IDirectDraw4", "RestoreAllSurfaces"), ComMethod("IDirectDraw7", "RestoreAllSurfaces")]
public static class IDirectDraw_RestoreAllSurfaces
{
    public static uint Call(uint self) => DD_OK;
}
