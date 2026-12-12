using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Changes palette entries (on the primary surface this changes the colours on screen).</summary>
[Dll(Dll), ComMethod("IDirectDrawPalette", "SetEntries")]
public static class IDirectDrawPalette_SetEntries
{
    public static uint Call(uint self, uint flags, uint start, uint count, uint entries)
    {
        var p = Pal(self);
        if (p == null || entries == 0 || start + count > 256) return DDERR_INVALIDPARAMS;
        for (uint i = 0; i < count; i++) p.Entries[start + i] = M.Read32(entries + i * 4);
        if (Current?.Primary?.Palette == p) MarkDirty();
        foreach (var s in new[] { Current?.Primary }) if (s?.Dc != 0 && s?.Palette == p) { E.Handles.Close(s!.Dc); s.Dc = 0; }
        return DD_OK;
    }
}
