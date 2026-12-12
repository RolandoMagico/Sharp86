using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Creates a surface: the primary surface (optionally with back buffers), off-screen surfaces, textures or z-buffers.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "CreateSurface"), ComMethod("IDirectDraw2", "CreateSurface"), ComMethod("IDirectDraw4", "CreateSurface"), ComMethod("IDirectDraw7", "CreateSurface")]
public static class IDirectDraw_CreateSurface
{
    public static uint Call(uint self, uint desc, uint ppSurface, uint outer) => CreateSurfaceCore(self, desc, ppSurface, outer);
}
