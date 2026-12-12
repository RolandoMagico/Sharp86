using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Makes the GDI surface visible (nothing to do).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "FlipToGDISurface"), ComMethod("IDirectDraw2", "FlipToGDISurface"), ComMethod("IDirectDraw4", "FlipToGDISurface"), ComMethod("IDirectDraw7", "FlipToGDISurface")]
public static class IDirectDraw_FlipToGDISurface
{
    public static uint Call(uint self) => DD_OK;
}
