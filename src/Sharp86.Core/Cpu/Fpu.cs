using System.Numerics;

namespace Sharp86.Cpu;

/// <content>
/// x87 FPU. Values are held internally as double (64 bit) instead of 80 bit –
/// sufficient for practically all application programs.
/// </content>
public sealed partial class X86Cpu
{
    /// <summary>FPU control word (default: all exceptions masked, 64-bit precision, round to nearest).</summary>
    public ushort FpuControl = 0x037F;

    private const ushort C0 = 0x100;
    private const ushort C1 = 0x200;
    private const ushort C2 = 0x400;
    private const ushort C3 = 0x4000;

    private readonly double[] st = new double[8];
    private readonly bool[] stEmpty = [true, true, true, true, true, true, true, true];
    private int top;

    private ushort fswFlags; // C0..C3 + exception bits (without TOP)

    /// <summary>Gets the FPU status word including the stack top (TOP).</summary>
    public ushort FpuStatus => (ushort)((this.fswFlags & ~0x3800) | (this.top << 11));

    /// <summary>Gets the value of ST(0).</summary>
    public double FpuTop => this.ST(0);

    /// <summary>Gets the number of used FPU registers.</summary>
    public int FpuDepth => this.stEmpty.Count(e => !e);

    // ---- 80-bit conversion

    /// <summary>Converts an 80-bit value (64-bit mantissa, sign and exponent) to double.</summary>
    /// <param name="mant">The mantissa with explicit integer bit.</param>
    /// <param name="sexp">Sign (bit 15) and biased exponent.</param>
    /// <returns>The nearest double.</returns>
    public static double FromExtended(ulong mant, ushort sexp)
    {
        bool neg = (sexp & 0x8000) != 0;
        int exp = sexp & 0x7FFF;
        double v;
        if (exp == 0 && mant == 0)
        {
            v = 0;
        }
        else if (exp == 0x7FFF)
        {
            v = (mant & 0x7FFFFFFFFFFFFFFF) == 0 ? double.PositiveInfinity : double.NaN;
        }
        else
        {
            v = Math.ScaleB((double)mant, exp - 16383 - 63);
        }

        return neg ? -v : v;
    }

    /// <summary>Converts a double to an 80-bit value.</summary>
    /// <param name="d">Number to convert.</param>
    /// <returns>The mantissa with explicit integer bit, and the sign (bit 15) with the biased exponent.</returns>
    public static (ulong Mant, ushort Sexp) ToExtended(double d)
    {
        ulong bits = BitConverter.DoubleToUInt64Bits(d);
        ushort sign = (ushort)((bits >> 63) != 0 ? 0x8000 : 0);
        int exp = (int)((bits >> 52) & 0x7FF);
        ulong frac = bits & 0xFFFFFFFFFFFFF;
        if (exp == 0 && frac == 0)
        {
            return (0, sign);
        }

        if (exp == 0x7FF)
        {
            return (0x8000000000000000 | (frac << 11), (ushort)(sign | 0x7FFF));
        }

        if (exp == 0)
        {
            int lz = BitOperations.LeadingZeroCount(frac);
            ulong m = frac << lz;
            int e = -1074 + 63 - lz + 16383;
            return (m, (ushort)(sign | e));
        }

        return (0x8000000000000000 | (frac << 11), (ushort)(sign | (exp - 1023 + 16383)));
    }

    /// <summary>Pushes a value onto the FPU stack.</summary>
    /// <param name="v">The value.</param>
    public void FpuPush(double v)
    {
        this.top = (this.top - 1) & 7;
        this.st[this.top] = v;
        this.stEmpty[this.top] = false;
    }

    /// <summary>Pops a value from the FPU stack.</summary>
    /// <returns>The value.</returns>
    public double FpuPop()
    {
        double v = this.st[this.top];
        this.stEmpty[this.top] = true;
        this.top = (this.top + 1) & 7;
        return v;
    }

    // ------------------------------------------------------------------ private helpers

    private static double Arith(int op, double a, double b) => op switch
    {
        0 => a + b,
        1 => a * b,
        4 => a - b,
        5 => b - a,
        6 => a / b,
        7 => b / a,
        _ => a,
    };

    private ref double ST(int i) => ref this.st[(this.top + i) & 7];

    private void SetCC(bool c0, bool c1, bool c2, bool c3)
    {
        this.fswFlags = (ushort)(this.fswFlags & ~(C0 | C1 | C2 | C3));
        if (c0)
        {
            this.fswFlags |= C0;
        }

        if (c1)
        {
            this.fswFlags |= C1;
        }

        if (c2)
        {
            this.fswFlags |= C2;
        }

        if (c3)
        {
            this.fswFlags |= C3;
        }
    }

    private void FCompare(double a, double b)
    {
        if (double.IsNaN(a) || double.IsNaN(b))
        {
            this.SetCC(true, false, true, true);
        }
        else if (a > b)
        {
            this.SetCC(false, false, false, false);
        }
        else if (a < b)
        {
            this.SetCC(true, false, false, false);
        }
        else
        {
            this.SetCC(false, false, false, true);
        }
    }

    private void FCompareEflags(double a, double b)
    {
        this.OF = this.SF = this.AF = false;
        if (double.IsNaN(a) || double.IsNaN(b))
        {
            this.ZF = this.PF = this.CF = true;
        }
        else if (a > b)
        {
            this.ZF = this.PF = this.CF = false;
        }
        else if (a < b)
        {
            this.ZF = this.PF = false;
            this.CF = true;
        }
        else
        {
            this.ZF = true;
            this.PF = this.CF = false;
        }
    }

    private double RoundByControl(double v) => ((this.FpuControl >> 10) & 3) switch
    {
        0 => Math.Round(v, MidpointRounding.ToEven),
        1 => Math.Floor(v),
        2 => Math.Ceiling(v),
        _ => Math.Truncate(v),
    };

    private long ToInt(double v, bool truncate, long min, long max, long indefinite)
    {
        if (double.IsNaN(v))
        {
            return indefinite;
        }

        double r = truncate ? Math.Truncate(v) : this.RoundByControl(v);
        if (r < min || r > max)
        {
            return indefinite;
        }

        return (long)r;
    }

    private double ReadExtended(uint a) => FromExtended(this.Mem.Read64(a), this.Mem.Read16(a + 8));

    private void WriteExtended(uint a, double v)
    {
        var (m, e) = ToExtended(v);
        this.Mem.Write64(a, m);
        this.Mem.Write16(a + 8, e);
    }

    private double ReadF32(uint a) => BitConverter.UInt32BitsToSingle(this.Mem.Read32(a));

    private double ReadF64(uint a) => BitConverter.UInt64BitsToDouble(this.Mem.Read64(a));

    private void WriteF32(uint a, double v) => this.Mem.Write32(a, BitConverter.SingleToUInt32Bits((float)v));

    private void WriteF64(uint a, double v) => this.Mem.Write64(a, BitConverter.DoubleToUInt64Bits(v));

    private ushort TagWord()
    {
        ushort tw = 0;
        for (int i = 0; i < 8; i++)
        {
            int tag;
            if (this.stEmpty[i])
            {
                tag = 3;
            }
            else if (this.st[i] == 0)
            {
                tag = 1;
            }
            else if (double.IsNaN(this.st[i]) || double.IsInfinity(this.st[i]))
            {
                tag = 2;
            }
            else
            {
                tag = 0;
            }

            tw |= (ushort)(tag << (i * 2));
        }

        return tw;
    }

    private void SetTagWord(ushort tw)
    {
        for (int i = 0; i < 8; i++)
        {
            this.stEmpty[i] = ((tw >> (i * 2)) & 3) == 3;
        }
    }

    private void FInit()
    {
        this.FpuControl = 0x037F;
        this.fswFlags = 0;
        this.top = 0;
        for (int i = 0; i < 8; i++)
        {
            this.stEmpty[i] = true;
            this.st[i] = 0;
        }
    }

    private void FStoreEnv(uint a)
    {
        this.Mem.Write32(a, this.FpuControl);
        this.Mem.Write32(a + 4, this.FpuStatus);
        this.Mem.Write32(a + 8, this.TagWord());
        for (uint i = 12; i < 28; i += 4)
        {
            this.Mem.Write32(a + i, 0);
        }
    }

    private void FLoadEnv(uint a)
    {
        this.FpuControl = this.Mem.Read16(a);
        ushort sw = this.Mem.Read16(a + 4);
        this.top = (sw >> 11) & 7;
        this.fswFlags = (ushort)(sw & ~0x3800);
        this.SetTagWord(this.Mem.Read16(a + 8));
    }

    private void FxSave(uint a)
    {
        this.Mem.Fill(a, 0, 512);
        this.Mem.Write16(a, this.FpuControl);
        this.Mem.Write16(a + 2, this.FpuStatus);
        byte ftw = 0;
        for (int i = 0; i < 8; i++)
        {
            if (!this.stEmpty[i])
            {
                ftw |= (byte)(1 << i);
            }
        }

        this.Mem.Write8(a + 4, ftw);
        this.Mem.Write32(a + 24, this.Mxcsr);
        this.Mem.Write32(a + 28, 0xFFFF);
        for (int i = 0; i < 8; i++)
        {
            this.WriteExtended(a + 32 + ((uint)i * 16), this.ST(i));
        }

        for (int i = 0; i < 8; i++)
        {
            this.Mem.Write(a + 160 + ((uint)i * 16), this.Xmm(i));
        }
    }

    private void FxRstor(uint a)
    {
        this.FpuControl = this.Mem.Read16(a);
        ushort sw = this.Mem.Read16(a + 2);
        this.top = (sw >> 11) & 7;
        this.fswFlags = (ushort)(sw & ~0x3800);
        byte ftw = this.Mem.Read8(a + 4);
        this.Mxcsr = this.Mem.Read32(a + 24);
        for (int i = 0; i < 8; i++)
        {
            this.ST(i) = this.ReadExtended(a + 32 + ((uint)i * 16));
        }

        for (int i = 0; i < 8; i++)
        {
            this.stEmpty[i] = (ftw & (1 << i)) == 0;
        }

        for (int i = 0; i < 8; i++)
        {
            this.Mem.Read(a + 160 + ((uint)i * 16), this.Xmm(i));
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    private void ExecuteFpu(byte op)
    {
        this.DecodeModRM();
        int reg = this.reg;
        if (!this.eIsReg)
        {
            uint a = this.ea;
            switch (op)
            {
                case 0xD8: this.FMemArith(reg, this.ReadF32(a)); return;
                case 0xDC: this.FMemArith(reg, this.ReadF64(a)); return;
                case 0xDA: this.FMemArith(reg, (int)this.Mem.Read32(a)); return;
                case 0xDE: this.FMemArith(reg, (short)this.Mem.Read16(a)); return;
                case 0xD9:
                    switch (reg)
                    {
                        case 0: this.FpuPush(this.ReadF32(a)); return;
                        case 2: this.WriteF32(a, this.ST(0)); return;
                        case 3: this.WriteF32(a, this.FpuPop()); return;
                        case 4: this.FLoadEnv(a); return;
                        case 5: this.FpuControl = this.Mem.Read16(a); return;
                        case 6: this.FStoreEnv(a); return;
                        case 7: this.Mem.Write16(a, this.FpuControl); return;
                    }

                    break;
                case 0xDB:
                    switch (reg)
                    {
                        case 0: this.FpuPush((int)this.Mem.Read32(a)); return;
                        case 1: this.Mem.Write32(a, (uint)this.ToInt(this.FpuPop(), true, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 2: this.Mem.Write32(a, (uint)this.ToInt(this.ST(0), false, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 3: this.Mem.Write32(a, (uint)this.ToInt(this.FpuPop(), false, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 5: this.FpuPush(this.ReadExtended(a)); return;
                        case 7: this.WriteExtended(a, this.FpuPop()); return;
                    }

                    break;
                case 0xDD:
                    switch (reg)
                    {
                        case 0: this.FpuPush(this.ReadF64(a)); return;
                        case 1: this.Mem.Write64(a, (ulong)this.ToInt(this.FpuPop(), true, long.MinValue, long.MaxValue, long.MinValue)); return;
                        case 2: this.WriteF64(a, this.ST(0)); return;
                        case 3: this.WriteF64(a, this.FpuPop()); return;
                        case 4:
                            {
                                this.FLoadEnv(a);
                                for (int k = 0; k < 8; k++)
                                {
                                    this.ST(k) = this.ReadExtended(a + 28 + ((uint)k * 10));
                                }

                                return;
                            }

                        case 6:
                            {
                                this.FStoreEnv(a);
                                for (int k = 0; k < 8; k++)
                                {
                                    this.WriteExtended(a + 28 + ((uint)k * 10), this.ST(k));
                                }

                                this.FInit();
                                return;
                            }

                        case 7: this.Mem.Write16(a, this.FpuStatus); return;
                    }

                    break;
                case 0xDF:
                    switch (reg)
                    {
                        case 0: this.FpuPush((short)this.Mem.Read16(a)); return;
                        case 1: this.Mem.Write16(a, (ushort)this.ToInt(this.FpuPop(), true, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 2: this.Mem.Write16(a, (ushort)this.ToInt(this.ST(0), false, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 3: this.Mem.Write16(a, (ushort)this.ToInt(this.FpuPop(), false, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 5: this.FpuPush((long)this.Mem.Read64(a)); return;
                        case 7: this.Mem.Write64(a, (ulong)this.ToInt(this.FpuPop(), false, long.MinValue, long.MaxValue, long.MinValue)); return;
                    }

                    break;
            }

            throw this.Illegal("x87");
        }

        int i = this.rm;
        switch (op)
        {
            case 0xD8:
                if (reg == 2)
                {
                    this.FCompare(this.ST(0), this.ST(i));
                    return;
                }

                if (reg == 3)
                {
                    this.FCompare(this.ST(0), this.ST(i));
                    this.FpuPop();
                    return;
                }

                this.ST(0) = Arith(reg, this.ST(0), this.ST(i));
                return;
            case 0xDC:
            case 0xDE:
                {
                    if (reg == 2 || reg == 3)
                    {
                        if (op == 0xDE && reg == 3 && i == 1)
                        {
                            this.FCompare(this.ST(0), this.ST(1));
                            this.FpuPop();
                            this.FpuPop();
                            return;
                        } // FCOMPP

                        this.FCompare(this.ST(0), this.ST(i));
                        if (reg == 3)
                        {
                            this.FpuPop();
                        }

                        return;
                    }

                    int r2 = reg switch { 4 => 5, 5 => 4, 6 => 7, 7 => 6, _ => reg };
                    this.ST(i) = Arith(r2, this.ST(i), this.ST(0));
                    if (op == 0xDE)
                    {
                        this.FpuPop();
                    }

                    return;
                }

            case 0xD9:
                switch (reg)
                {
                    case 0:
                        {
                            double v = this.ST(i);
                            this.FpuPush(v);
                            return;
                        }

                    case 1: (this.ST(0), this.ST(i)) = (this.ST(i), this.ST(0)); return;
                    case 2: return; // FNOP
                    case 3:
                        {
                            double v = this.ST(0);
                            this.ST(i) = v;
                            this.FpuPop();
                            return;
                        }
                }

                switch (0xC0 | (reg << 3) | i)
                {
                    case 0xE0: this.ST(0) = -this.ST(0); return;
                    case 0xE1: this.ST(0) = Math.Abs(this.ST(0)); return;
                    case 0xE4: this.FCompare(this.ST(0), 0.0); return;
                    case 0xE5: this.Fxam(); return;
                    case 0xE8: this.FpuPush(1.0); return;
                    case 0xE9: this.FpuPush(Math.Log2(10)); return;
                    case 0xEA: this.FpuPush(Math.Log2(Math.E)); return;
                    case 0xEB: this.FpuPush(Math.PI); return;
                    case 0xEC: this.FpuPush(Math.Log10(2)); return;
                    case 0xED: this.FpuPush(Math.Log(2)); return;
                    case 0xEE: this.FpuPush(0.0); return;
                    case 0xF0: this.ST(0) = Math.Pow(2, this.ST(0)) - 1; return;
                    case 0xF1:
                        {
                            double x = this.FpuPop();
                            this.ST(0) = this.ST(0) * Math.Log2(x);
                            return;
                        }

                    case 0xF2: this.ST(0) = Math.Tan(this.ST(0)); this.FpuPush(1.0); this.SetCC(false, false, false, false); return;
                    case 0xF3:
                        {
                            double x = this.FpuPop();
                            this.ST(0) = Math.Atan2(this.ST(0), x);
                            return;
                        }

                    case 0xF4:
                        {
                            double v = this.ST(0);
                            if (v == 0)
                            {
                                this.ST(0) = double.NegativeInfinity;
                                this.FpuPush(v);
                                return;
                            }

                            int e = Math.ILogB(v);
                            this.ST(0) = e;
                            this.FpuPush(Math.ScaleB(v, -e));
                            return;
                        }

                    case 0xF5:
                    case 0xF8:
                        {
                            double a = this.ST(0), b = this.ST(1);
                            double q = Math.Truncate(a / b);
                            this.ST(0) = ((reg << 3) | i) == 0x35 ? Math.IEEERemainder(a, b) : a % b;
                            long qi = double.IsFinite(q) ? (long)Math.Abs(q) : 0;
                            this.SetCC((qi & 4) != 0, (qi & 1) != 0, false, (qi & 2) != 0);
                            return;
                        }

                    case 0xF6: this.top = (this.top - 1) & 7; return;
                    case 0xF7: this.top = (this.top + 1) & 7; return;
                    case 0xF9:
                        {
                            double x = this.FpuPop();
                            this.ST(0) = this.ST(0) * Math.Log2(x + 1);
                            return;
                        }

                    case 0xFA: this.ST(0) = Math.Sqrt(this.ST(0)); return;
                    case 0xFB:
                        {
                            double v = this.ST(0);
                            this.ST(0) = Math.Sin(v);
                            this.FpuPush(Math.Cos(v));
                            this.SetCC(false, false, false, false);
                            return;
                        }

                    case 0xFC: this.ST(0) = this.RoundByControl(this.ST(0)); return;
                    case 0xFD: this.ST(0) = Math.ScaleB(this.ST(0), (int)Math.Truncate(this.ST(1))); return;
                    case 0xFE: this.ST(0) = Math.Sin(this.ST(0)); this.SetCC(false, false, false, false); return;
                    case 0xFF: this.ST(0) = Math.Cos(this.ST(0)); this.SetCC(false, false, false, false); return;
                }

                break;
            case 0xDA:
                switch (reg)
                {
                    case 0:
                        if (this.CF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 1:
                        if (this.ZF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 2:
                        if (this.CF || this.ZF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 3:
                        if (this.PF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 5:
                        if (i == 1)
                        {
                            this.FCompare(this.ST(0), this.ST(1));
                            this.FpuPop();
                            this.FpuPop();
                            return;
                        }

                        break;
                }

                break;
            case 0xDB:
                switch (reg)
                {
                    case 0:
                        if (!this.CF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 1:
                        if (!this.ZF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 2:
                        if (!this.CF && !this.ZF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 3:
                        if (!this.PF)
                        {
                            this.ST(0) = this.ST(i);
                        }

                        return;
                    case 4:
                        if (i == 2)
                        {
                            this.fswFlags &= 0x7F00;
                            return;
                        } // FNCLEX

                        if (i == 3)
                        {
                            this.FInit();
                            return;
                        }

                        return; // FENI/FDISI/FSETPM: NOP
                    case 5: case 6: this.FCompareEflags(this.ST(0), this.ST(i)); return; // FUCOMI / FCOMI
                }

                break;
            case 0xDD:
                switch (reg)
                {
                    case 0: this.stEmpty[(this.top + i) & 7] = true; return; // FFREE
                    case 2: this.ST(i) = this.ST(0); return;
                    case 3: this.ST(i) = this.ST(0); this.FpuPop(); return;
                    case 4: this.FCompare(this.ST(0), this.ST(i)); return;
                    case 5: this.FCompare(this.ST(0), this.ST(i)); this.FpuPop(); return;
                }

                break;
            case 0xDF:
                switch (reg)
                {
                    case 4:
                        if (i == 0)
                        {
                            this.SetReg(EAX, 2, this.FpuStatus);
                            return;
                        }

                        break;
                    case 5: case 6: this.FCompareEflags(this.ST(0), this.ST(i)); this.FpuPop(); return; // FUCOMIP / FCOMIP
                    case 0: this.stEmpty[(this.top + i) & 7] = true; this.FpuPop(); return; // FFREEP
                }

                break;
        }

        throw this.Illegal("x87");
    }

    private void FMemArith(int reg, double m)
    {
        if (reg == 2)
        {
            this.FCompare(this.ST(0), m);
            return;
        }

        if (reg == 3)
        {
            this.FCompare(this.ST(0), m);
            this.FpuPop();
            return;
        }

        this.ST(0) = Arith(reg, this.ST(0), m);
    }

    private void Fxam()
    {
        double v = this.ST(0);
        bool neg = double.IsNegative(v);
        if (this.stEmpty[this.top])
        {
            this.SetCC(true, neg, false, true);
        }
        else if (double.IsNaN(v))
        {
            this.SetCC(true, neg, false, false);
        }
        else if (double.IsInfinity(v))
        {
            this.SetCC(true, neg, true, false);
        }
        else if (v == 0)
        {
            this.SetCC(false, neg, false, true);
        }
        else if (double.IsSubnormal(v))
        {
            this.SetCC(false, neg, true, true);
        }
        else
        {
            this.SetCC(false, neg, true, false);
        }
    }
}
