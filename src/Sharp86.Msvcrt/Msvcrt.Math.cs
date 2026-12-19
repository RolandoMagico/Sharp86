using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: floating-point mathematics.</summary>
public static partial class Msvcrt
{
    [Export]
    public static double acos(double x) => Math.Acos(x);

    [Export]
    public static double acosh(double x) => Math.Acosh(x);

    [Export]
    public static double asin(double x) => Math.Asin(x);

    [Export]
    public static double asinh(double x) => Math.Asinh(x);

    [Export]
    public static double atan(double x) => Math.Atan(x);

    [Export]
    public static double atan2(double y, double x) => Math.Atan2(y, x);

    [Export]
    public static double atanh(double x) => Math.Atanh(x);

    [Export]
    public static double cbrt(double x) => Math.Cbrt(x);

    [Export]
    public static double ceil(double x) => Math.Ceiling(x);

    [Export("copysign")]
    [Export("_copysign")]
    public static double copysign(double x, double y) => Math.CopySign(x, y);

    [Export]
    public static double cos(double x) => Math.Cos(x);

    [Export]
    public static double cosh(double x) => Math.Cosh(x);

    [Export]
    public static double erf(double x)
    {
        double t = 1 / (1 + (0.3275911 * Math.Abs(x)));
        double y = 1 - (((((((((1.061405429 * t) - 1.453152027) * t) + 1.421413741) * t) - 0.284496736) * t) + 0.254829592) * t * Math.Exp(-x * x));
        return x >= 0 ? y : -y;
    }

    [Export]
    public static double erfc(double x) => 1 - erf(x);

    [Export]
    public static double exp(double x) => Math.Exp(x);

    [Export]
    public static double exp2(double x) => Math.Pow(2, x);

    [Export]
    public static double expm1(double x) => Math.Exp(x) - 1;

    [Export]
    public static double fabs(double x) => Math.Abs(x);

    [Export]
    public static double fdim(double x, double y) => x > y ? x - y : 0;

    [Export]
    public static double floor(double x) => Math.Floor(x);

    [Export]
    public static double fma(double x, double y, double z) => Math.FusedMultiplyAdd(x, y, z);

    [Export]
    public static double fmax(double x, double y) => Math.Max(x, y);

    [Export]
    public static double fmin(double x, double y) => Math.Min(x, y);

    [Export]
    public static double fmod(double x, double y) => x % y;

    [Export]
    public static double frexp(double x, uint pExp)
    {
        if (x == 0 || double.IsNaN(x) || double.IsInfinity(x))
        {
            M.Write32(pExp, 0);
            return x;
        }

        int e = Math.ILogB(x) + 1;
        M.Write32(pExp, (uint)e);
        return Math.ScaleB(x, -e);
    }

    [Export("hypot")]
    [Export("_hypot")]
    public static double hypot(double x, double y) => Math.Sqrt((x * x) + (y * y));

    [Export("ldexp")]
    [Export("scalbn")]
    [Export("_scalb")]
    public static double ldexp(double x, int e) => Math.ScaleB(x, e);

    [Export]
    public static double lgamma(double x)
    {
        if (x < 0.5)
        {
            return Math.Log(Math.PI / Math.Abs(Math.Sin(Math.PI * x))) - lgamma(1 - x);
        }

        double[] g = [0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7];
        x -= 1;
        double a = g[0];
        double t = x + 7.5;
        for (int i = 1; i < 9; i++)
        {
            a += g[i] / (x + i);
        }

        return (0.5 * Math.Log(2 * Math.PI)) + ((x + 0.5) * Math.Log(t)) - t + Math.Log(a);
    }

    [Export]
    public static long llrint(double x) => (long)Math.Round(x, MidpointRounding.ToEven);

    [Export]
    public static long llround(double x) => (long)Math.Round(x, MidpointRounding.AwayFromZero);

    [Export]
    public static double log(double x) => Math.Log(x);

    [Export]
    public static double log10(double x) => Math.Log10(x);

    [Export]
    public static double log1p(double x) => Math.Log(1 + x);

    [Export]
    public static double log2(double x) => Math.Log2(x);

    [Export]
    public static double logb(double x) => Math.ILogB(x);

    [Export]
    public static int lrint(double x) => (int)Math.Round(x, MidpointRounding.ToEven);

    [Export]
    public static int lround(double x) => (int)Math.Round(x, MidpointRounding.AwayFromZero);

    [Export]
    public static double modf(double x, uint pInt)
    {
        double i = Math.Truncate(x);
        M.Write64(pInt, BitConverter.DoubleToUInt64Bits(i));
        return x - i;
    }

    [Export]
    public static double nearbyint(double x) => Math.Round(x, MidpointRounding.ToEven);

    [Export]
    public static double nextafter(double x, double y) => x == y ? y : y > x ? Math.BitIncrement(x) : Math.BitDecrement(x);

    [Export]
    public static double pow(double x, double y) => Math.Pow(x, y);

    [Export]
    public static double remainder(double x, double y) => Math.IEEERemainder(x, y);

    [Export]
    public static double rint(double x) => Math.Round(x, MidpointRounding.ToEven);

    [Export]
    public static double round(double x) => Math.Round(x, MidpointRounding.AwayFromZero);

    [Export]
    public static double scalbln(double x, int e) => Math.ScaleB(x, e);

    [Export]
    public static double sin(double x) => Math.Sin(x);

    [Export]
    public static double sinh(double x) => Math.Sinh(x);

    [Export]
    public static double sqrt(double x) => Math.Sqrt(x);

    [Export]
    public static double tan(double x) => Math.Tan(x);

    [Export]
    public static double tanh(double x) => Math.Tanh(x);

    [Export]
    public static double tgamma(double x) => Math.Exp(lgamma(x)) * (x < 0 && Math.Floor(-x) % 2 == 0 ? -1 : 1);

    [Export]
    public static double trunc(double x) => Math.Truncate(x);

    [Export]
    public static double _CIacos() => Math.Acos(Pop());

    [Export]
    public static double _CIasin() => Math.Asin(Pop());

    [Export]
    public static double _CIatan() => Math.Atan(Pop());

    [Export]
    public static double _CIatan2()
    {
        double x = Pop(), y = Pop();
        return Math.Atan2(y, x);
    }

    [Export]
    public static double _CIcos() => Math.Cos(Pop());

    [Export]
    public static double _CIcosh() => Math.Cosh(Pop());

    [Export]
    public static double _CIexp() => Math.Exp(Pop());

    [Export]
    public static double _CIfmod()
    {
        double y = Pop(), x = Pop();
        return x % y;
    }

    [Export]
    public static double _CIlog() => Math.Log(Pop());

    [Export]
    public static double _CIlog10() => Math.Log10(Pop());

    [Export]
    public static double _CIpow()
    {
        double y = Pop(), x = Pop();
        return Math.Pow(x, y);
    }

    [Export]
    public static double _CIsin() => Math.Sin(Pop());

    [Export]
    public static double _CIsinh() => Math.Sinh(Pop());

    [Export]
    public static double _CIsqrt() => Math.Sqrt(Pop());

    [Export]
    public static double _CItan() => Math.Tan(Pop());

    [Export]
    public static double _CItanh() => Math.Tanh(Pop());
}
