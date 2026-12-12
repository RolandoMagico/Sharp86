using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetNearestPaletteIndex
{
    public static uint Call(uint hPal, uint color)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null || pal.Entries.Length == 0) return CLR_INVALID;
        int r = (int)(color & 0xFF), g = (int)((color >> 8) & 0xFF), b = (int)((color >> 16) & 0xFF);
        uint best = 0; int bestDist = int.MaxValue;
        for (int i = 0; i < pal.Entries.Length; i++)
        {
            uint c = pal.Entries[i];
            int dr = r - (int)(c & 0xFF), dg = g - (int)((c >> 8) & 0xFF), db = b - (int)((c >> 16) & 0xFF);
            int d = dr * dr + dg * dg + db * db;
            if (d < bestDist) { bestDist = d; best = (uint)i; if (d == 0) break; }
        }
        return best;
    }
}
