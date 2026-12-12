using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Compacts video memory (nothing to do).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "Compact"), ComMethod("IDirectDraw2", "Compact"), ComMethod("IDirectDraw4", "Compact"), ComMethod("IDirectDraw7", "Compact")]
public static class IDirectDraw_Compact
{
    public static uint Call(uint self) => DD_OK;
}
