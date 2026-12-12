using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

/// <summary>Converts an RGB colour into hue, luminance and saturation (0..240).</summary>
[Dll("shlwapi.dll")]
public static class ColorRGBToHLS
{
    public static void Call(uint rgb, uint pHue, uint pLum, uint pSat)
    {
        // HLS in the Windows range 0..240
        int r = (int)(rgb & 0xFF), g = (int)((rgb >> 8) & 0xFF), b = (int)((rgb >> 16) & 0xFF);
        int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        int l = ((max + min) * 240 + 255) / 510;
        int h = 0, s = 0;
        if (max != min)
        {
            int sum = max + min, diff = max - min;
            s = l <= 120 ? (diff * 240 + sum / 2) / sum : (diff * 240 + (510 - sum) / 2) / (510 - sum);
            double hue = r == max ? (double)(g - b) / diff : g == max ? 2 + (double)(b - r) / diff : 4 + (double)(r - g) / diff;
            h = (int)Math.Round(hue * 40);
            if (h < 0) h += 240;
            if (h >= 240) h -= 240;
        }
        if (pHue != 0) M.Write16(pHue, (ushort)h);
        if (pLum != 0) M.Write16(pLum, (ushort)l);
        if (pSat != 0) M.Write16(pSat, (ushort)s);
    }
}
