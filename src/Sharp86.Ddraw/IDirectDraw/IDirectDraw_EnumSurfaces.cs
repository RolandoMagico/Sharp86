using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Enumerates existing surfaces (none are reported).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "EnumSurfaces"), ComMethod("IDirectDraw2", "EnumSurfaces"), ComMethod("IDirectDraw4", "EnumSurfaces"), ComMethod("IDirectDraw7", "EnumSurfaces")]
public static class IDirectDraw_EnumSurfaces
{
    public static uint Call(uint self, uint flags, uint desc, uint context, uint callback) => DD_OK;
}
