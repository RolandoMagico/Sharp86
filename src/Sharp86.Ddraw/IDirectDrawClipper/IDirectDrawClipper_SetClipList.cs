using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets an explicit clip list (RGNDATA).</summary>
[Dll(Dll), ComMethod("IDirectDrawClipper", "SetClipList")]
public static class IDirectDrawClipper_SetClipList
{
    public static uint Call(uint self, uint rgnData, uint flags)
    {
        var c = Clip(self);
        if (c == null) return DDERR_INVALIDOBJECT;
        if (c.Hwnd != 0) return 0x887600D1; // DDERR_CLIPPERISUSINGHWND
        if (rgnData == 0) { c.ClipList = null; return DD_OK; }
        uint n = M.Read32(rgnData + 8);
        c.ClipList = Enumerable.Range(0, (int)n).Select(i => G.ReadRect(rgnData + 32 + (uint)i * 16)).ToArray();
        return DD_OK;
    }
}
