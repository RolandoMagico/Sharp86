using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Restores the desktop display mode.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "RestoreDisplayMode"), ComMethod("IDirectDraw2", "RestoreDisplayMode"), ComMethod("IDirectDraw4", "RestoreDisplayMode"), ComMethod("IDirectDraw7", "RestoreDisplayMode")]
public static class IDirectDraw_RestoreDisplayMode
{
    public static uint Call(uint self)
    {
        var dd = Draw(self);
        if (dd != null && dd.ModeChanged) { U32.SetScreenMode(1920, 1080, 32); dd.ModeChanged = false; }
        return DD_OK;
    }
}
