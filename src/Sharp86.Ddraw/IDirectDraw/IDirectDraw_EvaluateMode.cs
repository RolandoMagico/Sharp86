using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Evaluates a display mode test (not supported).</summary>
[Dll(Dll), ComMethod("IDirectDraw7", "EvaluateMode")]
public static class IDirectDraw_EvaluateMode
{
    public static uint Call(uint self, uint flags, uint pTimeout) => DDERR_UNSUPPORTED;
}
