using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

/// <summary>Converts hue, luminance and saturation (0..240) into an RGB colour.</summary>
[Dll("shlwapi.dll")]
public static class ColorHLSToRGB
{
    public static uint Call(uint hue, uint lum, uint sat)
    {
        double h = (ushort)hue / 240.0, l = (ushort)lum / 240.0, s = (ushort)sat / 240.0;
        double r, g, b;
        if (s == 0) r = g = b = l;
        else
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
            double Hue(double t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                return t < 1 / 6.0 ? p + (q - p) * 6 * t : t < 0.5 ? q : t < 2 / 3.0 ? p + (q - p) * (2 / 3.0 - t) * 6 : p;
            }
            r = Hue(h + 1 / 3.0); g = Hue(h); b = Hue(h - 1 / 3.0);
        }
        uint C(double v) => (uint)Math.Clamp((int)Math.Round(v * 255), 0, 255);
        return C(r) | (C(g) << 8) | (C(b) << 16);
    }
}
