using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Checks whether the cooperative level allows drawing (always).</summary>
[Dll(Dll), ComMethod("IDirectDraw4", "TestCooperativeLevel"), ComMethod("IDirectDraw7", "TestCooperativeLevel")]
public static class IDirectDraw_TestCooperativeLevel
{
    public static uint Call(uint self) => DD_OK;
}
