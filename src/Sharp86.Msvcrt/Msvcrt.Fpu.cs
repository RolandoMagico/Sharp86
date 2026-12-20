using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: floating-point control word and environment.</content>
public static partial class Msvcrt
{
    public static uint Fpcw = 0x9001F;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int feclearexcept(int e) => 0;

    [Export]
    public static int fegetenv(uint p)
    {
        M.Fill(p, 0, 8);
        return 0;
    }

    [Export]
    public static int fegetround() => 0;

    [Export]
    public static int feholdexcept(uint p) => 0;

    [Export]
    public static int fesetenv(uint p) => 0;

    [Export]
    public static int fesetround(int r) => 0;

    [Export]
    public static int fetestexcept(int e) => 0;

    [Export]
    public static int feupdateenv(uint p) => 0;

    [Export]
    public static uint _clearfp() => 0;

    [Export]
    public static uint _control87(uint value, uint mask) => _controlfp(value, mask);

    [Export]
    public static uint _controlfp(uint value, uint mask)
    {
        Fpcw = (Fpcw & ~mask) | (value & mask);
        return Fpcw;
    }

    [Export]
    public static int _controlfp_s(uint pCur, uint value, uint mask)
    {
        uint r = _controlfp(value, mask);
        M.WriteOptional32(pCur, r);

        return 0;
    }

    [Export]
    public static void _fpreset()
    {
    }

    [Export]
    public static uint _statusfp() => 0;

    [Export]
    public static void _statusfp2(uint a, uint b)
    {
        M.WriteOptional32(a, 0);
        M.WriteOptional32(b, 0);
    }

    [Export]
    public static int __control87_2(uint value, uint mask, uint px87, uint psse)
    {
        _controlfp(value, mask);
        M.WriteOptional32(px87, Fpcw);
        M.WriteOptional32(psse, Fpcw);

        return 1;
    }

    [Export("__fpecode")]
    public static uint __fpecode() => D(O_strings + 0x84);
}
