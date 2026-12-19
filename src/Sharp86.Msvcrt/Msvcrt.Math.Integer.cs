using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: integer arithmetic and compiler helpers.</summary>
public static partial class Msvcrt
{
    public // MSVC intrinsics: arguments on the FPU stack instead of the memory stack
    static double Pop() => CPU.FpuPop();
    public static ulong EdxEax => ((ulong)CPU.R[X86Cpu.EDX] << 32) | CPU.R[X86Cpu.EAX];
    public static int Cl => (int)(CPU.R[X86Cpu.ECX] & 0xFF);

    public static uint _randState = 1;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int abs(int x) => Math.Abs(x);

    [Export("div")]
    [Export("ldiv")]
    public static long div(int a, int b) => (uint)(a / b) | ((long)(uint)(a % b) << 32);

    [Export]
    public static int labs(int x) => Math.Abs(x);

    [Export("llabs")]
    [Export("_abs64")]
    public static long llabs(long x) => Math.Abs(x);

    [Export]
    public static int rand()
    {
        _randState = _randState * 214013 + 2531011;
        return (int)((_randState >> 16) & 0x7FFF);
    }

    [Export]
    public static int rand_s(uint p)
    {
        M.Write32(p, (uint)Random.Shared.NextInt64(0, 0x100000000));
        return 0;
    }

    [Export]
    public static void srand(uint seed) => _randState = seed;

    [Export]
    [Stdcall]
    public static long _alldiv(long a, long b) => b == 0 ? throw new GuestException(GuestException.IntDivideByZero, "Division by zero (_alldiv)") : a / b;

    // 64-bit arithmetic helpers of the MSVC compiler (stdcall)
    [Export]
    [Stdcall]
    public static long _allmul(long a, long b) => unchecked(a * b);

    [Export]
    [Stdcall]
    public static long _allrem(long a, long b) => b == 0 ? throw new GuestException(GuestException.IntDivideByZero, "Division by zero (_allrem)") : a % b;

    [Export]
    public static ulong _allshl() => Cl >= 64 ? 0 : EdxEax << Cl;

    [Export]
    public static long _allshr() => (long)EdxEax >> Math.Min(Cl, 63);

    [Export]
    [Stdcall]
    public static ulong _aulldiv(ulong a, ulong b) => b == 0 ? throw new GuestException(GuestException.IntDivideByZero, "Division by zero (_aulldiv)") : a / b;

    [Export]
    [Stdcall]
    public static ulong _aullrem(ulong a, ulong b) => b == 0 ? throw new GuestException(GuestException.IntDivideByZero, "Division by zero (_aullrem)") : a % b;

    [Export]
    public static ulong _aullshr() => Cl >= 64 ? 0 : EdxEax >> Cl;

    [Export]
    public static ulong _byteswap_uint64(ulong v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    [Export]
    public static uint _byteswap_ulong(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    [Export]
    public static uint _byteswap_ushort(uint v) => ((v & 0xFF) << 8) | ((v >> 8) & 0xFF);

    // _ftol: ST0 -> EDX:EAX (truncated)
    [Export("_ftol")]
    [Export("_ftol2")]
    [Export("_ftol2_sse")]
    public static long _ftol()
    {
        double v = Pop();
        return double.IsNaN(v) || v >= 9.2233720368547758E18 || v < -9.2233720368547758E18 ? long.MinValue : (long)Math.Truncate(v);
    }

    [Export]
    public static uint _ftoui()
    {
        double v = Pop();
        return v <= 0 || double.IsNaN(v) ? 0 : (uint)Math.Truncate(v);
    }

    [Export]
    public static ulong _ftoul()
    {
        double v = Pop();
        return v <= 0 || double.IsNaN(v) ? 0 : (ulong)Math.Truncate(v);
    }

    [Export]
    public static uint _rotl(uint v, int s) => System.Numerics.BitOperations.RotateLeft(v, s);

    [Export]
    public static uint _rotr(uint v, int s) => System.Numerics.BitOperations.RotateRight(v, s);
}
