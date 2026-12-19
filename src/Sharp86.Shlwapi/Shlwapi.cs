using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>shlwapi.dll (paths, strings, colours): string and colour functions.</summary>
[Dll("shlwapi.dll")]
public static partial class Shlwapi
{
    /// <summary>Converts hue, luminance and saturation (0..240) into an RGB colour.</summary>
    [Export]
    public static uint ColorHLSToRGB(uint hue, uint lum, uint sat)
    {
        double h = (ushort)hue / 240.0, l = (ushort)lum / 240.0, s = (ushort)sat / 240.0;
        double r, g, b;
        if (s == 0)
        {
            r = g = b = l;
        }
        else
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - (l * s), p = (2 * l) - q;
            double Hue(double t)
            {
                if (t < 0)
                {
                    t += 1;
                }

                if (t > 1)
                {
                    t -= 1;
                }

                return t < 1 / 6.0 ? p + ((q - p) * 6 * t) : t < 0.5 ? q : t < 2 / 3.0 ? p + ((q - p) * ((2 / 3.0) - t) * 6) : p;
            }

            r = Hue(h + (1 / 3.0));
            g = Hue(h);
            b = Hue(h - (1 / 3.0));
        }

        uint C(double v) => (uint)Math.Clamp((int)Math.Round(v * 255), 0, 255);
        return C(r) | (C(g) << 8) | (C(b) << 16);
    }

    /// <summary>Converts an RGB colour into hue, luminance and saturation (0..240).</summary>
    [Export]
    public static void ColorRGBToHLS(uint rgb, uint pHue, uint pLum, uint pSat)
    {
        // HLS in the Windows range 0..240
        int r = (int)(rgb & 0xFF), g = (int)((rgb >> 8) & 0xFF), b = (int)((rgb >> 16) & 0xFF);
        int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        int l = (((max + min) * 240) + 255) / 510;
        int h = 0, s = 0;
        if (max != min)
        {
            int sum = max + min, diff = max - min;
            s = l <= 120 ? ((diff * 240) + (sum / 2)) / sum : ((diff * 240) + ((510 - sum) / 2)) / (510 - sum);
            double hue = r == max ? (double)(g - b) / diff : g == max ? 2 + ((double)(b - r) / diff) : 4 + ((double)(r - g) / diff);
            h = (int)Math.Round(hue * 40);
            if (h < 0)
            {
                h += 240;
            }

            if (h >= 240)
            {
                h -= 240;
            }
        }

        if (pHue != 0)
        {
            M.Write16(pHue, (ushort)h);
        }

        if (pLum != 0)
        {
            M.Write16(pLum, (ushort)l);
        }

        if (pSat != 0)
        {
            M.Write16(pSat, (ushort)s);
        }
    }

    [Export]
    public static uint StrChrA(uint s, uint c)
    {
        int i = A(s).IndexOf((char)c);
        return i < 0 ? 0 : s + (uint)i;
    }

    [Export]
    public static uint StrChrW(uint s, uint c)
    {
        int i = U(s).IndexOf((char)c);
        return i < 0 ? 0 : s + ((uint)i * 2);
    }

    [Export]
    public static int StrCmpIA(uint a, uint b) => Math.Sign(string.Compare(A(a), A(b), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int StrCmpIW(uint a, uint b) => Math.Sign(string.Compare(U(a), U(b), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int StrCmpNIW(uint a, uint b, int n) => Math.Sign(string.Compare(M.ReadUtf16(a, n), M.ReadUtf16(b, n), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int StrCmpW(uint a, uint b) => Math.Sign(string.CompareOrdinal(U(a), U(b)));

    [Export]
    public static uint StrDupA(uint s) => Kernel32.AllocAnsiCp(A(s));

    [Export]
    public static uint StrDupW(uint s) => E.AllocUtf16(U(s));

    [Export]
    public static uint StrRChrW(uint s, uint end, uint c)
    {
        int i = U(s).LastIndexOf((char)c);
        return i < 0 ? 0 : s + ((uint)i * 2);
    }

    [Export]
    public static uint StrStrA(uint h, uint n)
    {
        int i = A(h).IndexOf(A(n), StringComparison.Ordinal);
        return i < 0 ? 0 : h + (uint)i;
    }

    [Export]
    public static uint StrStrIA(uint h, uint n)
    {
        int i = A(h).IndexOf(A(n), StringComparison.OrdinalIgnoreCase);
        return i < 0 ? 0 : h + (uint)i;
    }

    [Export]
    public static uint StrStrIW(uint h, uint n)
    {
        int i = U(h).IndexOf(U(n), StringComparison.OrdinalIgnoreCase);
        return i < 0 ? 0 : h + ((uint)i * 2);
    }

    [Export]
    public static uint StrStrW(uint h, uint n)
    {
        int i = U(h).IndexOf(U(n), StringComparison.Ordinal);
        return i < 0 ? 0 : h + ((uint)i * 2);
    }

    [Export]
    public static int StrToIntA(uint s) => int.TryParse(new string(A(s).TakeWhile(c => char.IsDigit(c) || c == '-').ToArray()), out var v) ? v : 0;

    [Export]
    public static int StrToIntW(uint s) => int.TryParse(new string(U(s).TakeWhile(c => char.IsDigit(c) || c == '-').ToArray()), out var v) ? v : 0;
}
