using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Initializes a DirectDraw object created with CoCreateInstance (already initialized).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "Initialize"), ComMethod("IDirectDraw2", "Initialize"), ComMethod("IDirectDraw4", "Initialize"), ComMethod("IDirectDraw7", "Initialize")]
public static class IDirectDraw_Initialize
{
    public static uint Call(uint self, uint guid) => DDERR_ALREADYINITIALIZED;
}
