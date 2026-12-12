using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns palette entries (PALETTEENTRY).</summary>
[Dll(Dll), ComMethod("IDirectDrawPalette", "GetEntries")]
public static class IDirectDrawPalette_GetEntries
{
    public static uint Call(uint self, uint flags, uint start, uint count, uint entries)
    {
        var p = Pal(self);
        if (p == null || entries == 0 || start + count > 256) return DDERR_INVALIDPARAMS;
        for (uint i = 0; i < count; i++) M.Write32(entries + i * 4, p.Entries[start + i]);
        return DD_OK;
    }
}
