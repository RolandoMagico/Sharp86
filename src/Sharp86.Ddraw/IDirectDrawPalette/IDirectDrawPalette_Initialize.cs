using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Initializes a palette (already initialized).</summary>
[Dll(Dll), ComMethod("IDirectDrawPalette", "Initialize")]
public static class IDirectDrawPalette_Initialize
{
    public static uint Call(uint self, uint dd, uint flags, uint entries) => DDERR_ALREADYINITIALIZED;
}
