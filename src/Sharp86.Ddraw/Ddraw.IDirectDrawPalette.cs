using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ddraw.dll: the IDirectDrawPalette interface.</summary>
public static partial class Ddraw
{
    /// <summary>Returns the palette capabilities.</summary>
    [ComMethod("IDirectDrawPalette", "GetCaps")]
    public static uint IDirectDrawPalette_GetCaps(uint self, uint pCaps)
    {
        if (pCaps != 0)
        {
            M.Write32(pCaps, Pal(self)?.Caps ?? 0);
        }

        return DD_OK;
    }

    /// <summary>Returns palette entries (PALETTEENTRY).</summary>
    [ComMethod("IDirectDrawPalette", "GetEntries")]
    public static uint IDirectDrawPalette_GetEntries(uint self, uint flags, uint start, uint count, uint entries)
    {
        var p = Pal(self);
        if (p == null || entries == 0 || start + count > 256)
        {
            return DDERR_INVALIDPARAMS;
        }

        for (uint i = 0; i < count; i++)
        {
            M.Write32(entries + (i * 4), p.Entries[start + i]);
        }

        return DD_OK;
    }

    /// <summary>Initializes a palette (already initialized).</summary>
    [ComMethod("IDirectDrawPalette", "Initialize")]
    public static uint IDirectDrawPalette_Initialize(uint self, uint dd, uint flags, uint entries) => DDERR_ALREADYINITIALIZED;

    /// <summary>Changes palette entries (on the primary surface this changes the colours on screen).</summary>
    [ComMethod("IDirectDrawPalette", "SetEntries")]
    public static uint IDirectDrawPalette_SetEntries(uint self, uint flags, uint start, uint count, uint entries)
    {
        var p = Pal(self);
        if (p == null || entries == 0 || start + count > 256)
        {
            return DDERR_INVALIDPARAMS;
        }

        for (uint i = 0; i < count; i++)
        {
            p.Entries[start + i] = M.Read32(entries + (i * 4));
        }

        if (Current?.Primary?.Palette == p)
        {
            MarkDirty();
        }

        foreach (var s in new[] { Current?.Primary })
        {
            if (s?.Dc != 0 && s?.Palette == p)
            {
                E.Handles.Close(s!.Dc);
                s.Dc = 0;
            }
        }

        return DD_OK;
    }
}
