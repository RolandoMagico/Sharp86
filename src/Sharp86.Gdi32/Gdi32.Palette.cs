using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: palettes and colour management.</content>
public static partial class Gdi32
{
    [Export]
    public static bool AnimatePalette(uint hPal, uint start, uint count, uint pEntries) =>
        SetPaletteEntries(hPal, start, count, pEntries) > 0;

    [Export]
    public static uint CreateHalftonePalette(uint hdc)
    {
        var entries = new uint[256];
        int idx = 0;
        for (int r = 0; r < 6; r++)
        {
            for (int g = 0; g < 6; g++)
            {
                for (int b = 0; b < 6; b++)
                {
                    entries[idx++] = (uint)((r * 51) | ((g * 51) << 8) | ((b * 51) << 16));
                }
            }
        }

        while (idx < 256)
        {
            entries[idx++] = 0xFFFFFF;
        }

        var pal = new GdiPalette { Entries = entries };
        pal.Handle = E.Handles.Add(pal);
        return pal.Handle;
    }

    [Export]
    public static uint CreatePalette(uint pLogPal)
    {
        if (pLogPal == 0)
        {
            return 0;
        }

        int n = M.Read16(pLogPal + 2);
        var entries = new uint[n];
        for (int i = 0; i < n; i++)
        {
            entries[i] = M.Read32(pLogPal + 4 + ((uint)i * 4)) & 0x00FFFFFFu;
        }

        var pal = new GdiPalette { Entries = entries };
        pal.Handle = E.Handles.Add(pal);
        return pal.Handle;
    }

    [Export]
    public static bool GetColorAdjustment(uint hdc, uint pca)
    {
        if (pca == 0)
        {
            return false;
        }

        M.Fill(pca, 0, 24);
        M.Write16(pca, 24);        // caSize
        M.Write16(pca + 4, 10000); // caIlluminantIndex / default
        M.Write16(pca + 6, 10000);
        M.Write16(pca + 8, 10000);
        M.Write16(pca + 10, 10000);
        return true;
    }

    [Export]
    public static bool GetDeviceGammaRamp(uint hdc, uint pRamp)
    {
        if (GetDc(hdc) == null || pRamp == 0)
        {
            return false;
        }

        M.Write(pRamp, State.SystemGammaRamp);
        return true;
    }

    [Export]
    public static uint GetNearestColor(uint hdc, uint color) => GetDc(hdc) != null ? color & 0x00FFFFFFu : CLR_INVALID;

    [Export]
    public static uint GetNearestPaletteIndex(uint hPal, uint color)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null || pal.Entries.Length == 0)
        {
            return CLR_INVALID;
        }

        int r = (int)(color & 0xFF), g = (int)((color >> 8) & 0xFF), b = (int)((color >> 16) & 0xFF);
        uint best = 0;
        int bestDist = int.MaxValue;
        for (int i = 0; i < pal.Entries.Length; i++)
        {
            uint c = pal.Entries[i];
            int dr = r - (int)(c & 0xFF), dg = g - (int)((c >> 8) & 0xFF), db = b - (int)((c >> 16) & 0xFF);
            int d = (dr * dr) + (dg * dg) + (db * db);
            if (d < bestDist)
            {
                bestDist = d;
                best = (uint)i;
                if (d == 0)
                {
                    break;
                }
            }
        }

        return best;
    }

    [Export]
    public static uint GetPaletteEntries(uint hPal, uint start, uint count, uint pEntries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null)
        {
            return 0;
        }

        if (pEntries == 0)
        {
            return (uint)pal.Entries.Length;
        }

        uint copied = 0;
        for (uint i = 0; i < count && start + i < (uint)pal.Entries.Length; i++)
        {
            M.Write32(pEntries + (i * 4), pal.Entries[start + i]);
            copied++;
        }

        return copied;
    }

    [Export]
    public static uint GetSystemPaletteEntries(uint hdc, uint start, uint count, uint pEntries) =>
        GetPaletteEntries(State.Stock[DEFAULT_PALETTE], start, count, pEntries);

    [Export]
    public static uint GetSystemPaletteUse(uint hdc) => 1;

    [Export]
    public static uint RealizePalette(uint hdc) => GetDc(hdc) != null ? 0u : HGDI_ERROR;

    [Export]
    public static bool ResizePalette(uint hPal, uint entries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null)
        {
            return false;
        }

        Array.Resize(ref pal.Entries, (int)entries);
        return true;
    }

    [Export]
    public static uint SelectPalette(uint hdc, uint hPal, bool bForceBkgd)
    {
        var dc = GetDc(hdc);
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (dc == null || pal == null)
        {
            return 0;
        }

        uint old = dc.S.Palette.Handle;
        dc.S.Palette = pal;
        return old;
    }

    [Export]
    public static bool SetColorAdjustment(uint hdc, uint pca) => true;

    [Export]
    public static bool SetDeviceGammaRamp(uint hdc, uint pRamp)
    {
        if (GetDc(hdc) == null || pRamp == 0)
        {
            return false;
        }

        State.SystemGammaRamp = M.ReadBytes(pRamp, 256 * 3 * 2);
        return true;
    }

    [Export]
    public static int SetICMMode(uint hdc, int mode) => 1;

    [Export]
    public static uint SetPaletteEntries(uint hPal, uint start, uint count, uint pEntries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null || pEntries == 0)
        {
            return 0;
        }

        uint updated = 0;
        for (uint i = 0; i < count && start + i < (uint)pal.Entries.Length; i++)
        {
            pal.Entries[start + i] = M.Read32(pEntries + (i * 4)) & 0x00FFFFFFu;
            updated++;
        }

        return updated;
    }

    [Export]
    public static uint SetSystemPaletteUse(uint hdc, uint use) => 1;

    [Export]
    public static bool UpdateColors(uint hdc) => true;
}
