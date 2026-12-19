using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: single-precision functions and classification.</summary>
public static partial class Msvcrt
{
    [Export]
    public static float acosf(float x) => MathF.Acos(x);

    [Export]
    public static float asinf(float x) => MathF.Asin(x);

    [Export]
    public static float atan2f(float y, float x) => MathF.Atan2(y, x);

    [Export]
    public static float atanf(float x) => MathF.Atan(x);

    [Export]
    public static float ceilf(float x) => MathF.Ceiling(x);

    [Export]
    public static float cosf(float x) => MathF.Cos(x);

    [Export]
    public static float expf(float x) => MathF.Exp(x);

    [Export]
    public static float fabsf(float x) => MathF.Abs(x);

    [Export]
    public static float floorf(float x) => MathF.Floor(x);

    [Export]
    public static float fmodf(float x, float y) => x % y;

    [Export]
    public static float log10f(float x) => MathF.Log10(x);

    [Export]
    public static float logf(float x) => MathF.Log(x);

    [Export]
    public static float powf(float x, float y) => MathF.Pow(x, y);

    [Export]
    public static float roundf(float x) => MathF.Round(x, MidpointRounding.AwayFromZero);

    // float variants (UCRT)
    [Export]
    public static float sinf(float x) => MathF.Sin(x);

    [Export]
    public static float sqrtf(float x) => MathF.Sqrt(x);

    [Export]
    public static float tanf(float x) => MathF.Tan(x);

    [Export]
    public static float truncf(float x) => MathF.Truncate(x);

    [Export]
    public static double _chgsign(double x) => -x;

    [Export]
    public static int _dclass(double x) => double.IsNaN(x) ? 2 : double.IsInfinity(x) ? 1 : x == 0 ? 0 : double.IsSubnormal(x) ? -2 : -1;

    [Export]
    public static int _dsign(double x) => double.IsNegative(x) ? 1 : 0;

    [Export]
    public static int _dtest(uint p) => _dclass(BitConverter.UInt64BitsToDouble(M.Read64(p)));

    [Export]
    public static int _fdclass(float x) => _dclass(x);

    [Export]
    public static int _finite(double x) => double.IsFinite(x) ? 1 : 0;

    [Export]
    public static int _finitef(float x) => float.IsFinite(x) ? 1 : 0;

    [Export]
    public static int _fpclass(double x)
    {
        if (double.IsNaN(x))
        {
            return 2;
        }

        bool neg = double.IsNegative(x);
        if (double.IsInfinity(x))
        {
            return neg ? 4 : 0x200;
        }

        if (x == 0)
        {
            return neg ? 0x20 : 0x40;
        }

        if (double.IsSubnormal(x))
        {
            return neg ? 0x10 : 0x80;
        }

        return neg ? 8 : 0x100;
    }

    [Export]
    [DataExport]
    public static uint _HUGE(ApiCall c) => D(O_huge);

    [Export]
    public static int _isnan(double x) => double.IsNaN(x) ? 1 : 0;

    [Export]
    public static int _isnanf(float x) => float.IsNaN(x) ? 1 : 0;

    [Export]
    public static double _logb(double x) => Math.ILogB(x);

    [Export]
    public static double _nextafter(double x, double y) => nextafter(x, y);
}
