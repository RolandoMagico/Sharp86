using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Creates a palette from PALETTEENTRY values.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "CreatePalette"), ComMethod("IDirectDraw2", "CreatePalette"), ComMethod("IDirectDraw4", "CreatePalette"), ComMethod("IDirectDraw7", "CreatePalette")]
public static class IDirectDraw_CreatePalette
{
    public static uint Call(uint self, uint flags, uint entries, uint ppPalette, uint outer)
    {
        if (ppPalette == 0) return DDERR_INVALIDPARAMS;
        if (outer != 0) return DDERR_NOAGGREGATION;
        var p = new Palette { Caps = flags };
        int count = (flags & DDPCAPS_4BIT) != 0 ? 16 : (flags & 0x2) != 0 ? 4 : (flags & 0x800) != 0 ? 2 : 256;
        for (int i = 0; i < count && entries != 0; i++) p.Entries[i] = M.Read32(entries + (uint)i * 4);
        M.Write32(ppPalette, E.Com.Expose(p, "IDirectDrawPalette"));
        return DD_OK;
    }
}
