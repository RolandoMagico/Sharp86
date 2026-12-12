using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets DirectDraw compatibility flags (accepted).</summary>
[Dll(Dll)]
public static class SetAppCompatData
{
    public static uint Call(uint type, uint value) => DD_OK;
}
