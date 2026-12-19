using System.Numerics;

namespace Sharp86.Cpu;

/// <summary>
/// x87 FPU. Values are held internally as double (64 bit) instead of 80 bit –
/// sufficient for practically all application programs.
/// </summary>
public sealed partial class X86Cpu
{
    readonly double[] _st = new double[8];
    readonly bool[] _stEmpty = [true, true, true, true, true, true, true, true];
    int _top;
    public ushort FpuControl = 0x037F;
    ushort _fswFlags; // C0..C3 + exception bits (without TOP)

    const ushort C0 = 0x100;
    const ushort C1 = 0x200;
    const ushort C2 = 0x400;
    const ushort C3 = 0x4000;

    public ushort FpuStatus => (ushort)((_fswFlags & ~0x3800) | (_top << 11));

    ref double ST(int i) => ref _st[(_top + i) & 7];

    public void FpuPush(double v)
    {
        _top = (_top - 1) & 7;
        _st[_top] = v;
        _stEmpty[_top] = false;
    }

    public double FpuPop()
    {
        double v = _st[_top];
        _stEmpty[_top] = true;
        _top = (_top + 1) & 7;
        return v;
    }

    public double FpuTop => ST(0);
    public int FpuDepth => _stEmpty.Count(e => !e);

    void SetCC(bool c0, bool c1, bool c2, bool c3)
    {
        _fswFlags = (ushort)(_fswFlags & ~(C0 | C1 | C2 | C3));
        if (c0)
        {
            _fswFlags |= C0;
        }

        if (c1)
        {
            _fswFlags |= C1;
        }

        if (c2)
        {
            _fswFlags |= C2;
        }

        if (c3)
        {
            _fswFlags |= C3;
        }
    }

    void FCompare(double a, double b)
    {
        if (double.IsNaN(a) || double.IsNaN(b))
        {
            SetCC(true, false, true, true);
        }
        else if (a > b)
        {
            SetCC(false, false, false, false);
        }
        else if (a < b)
        {
            SetCC(true, false, false, false);
        }
        else
        {
            SetCC(false, false, false, true);
        }
    }

    void FCompareEflags(double a, double b)
    {
        OF = SF = AF = false;
        if (double.IsNaN(a) || double.IsNaN(b))
        {
            ZF = PF = CF = true;
        }
        else if (a > b)
        {
            ZF = PF = CF = false;
        }
        else if (a < b)
        {
            ZF = PF = false;
            CF = true;
        }
        else
        {
            ZF = true;
            PF = CF = false;
        }
    }

    double RoundByControl(double v) => ((FpuControl >> 10) & 3) switch
    {
        0 => Math.Round(v, MidpointRounding.ToEven),
        1 => Math.Floor(v),
        2 => Math.Ceiling(v),
        _ => Math.Truncate(v),
    };

    long ToInt(double v, bool truncate, long min, long max, long indefinite)
    {
        if (double.IsNaN(v))
        {
            return indefinite;
        }

        double r = truncate ? Math.Truncate(v) : RoundByControl(v);
        if (r < min || r > max)
        {
            return indefinite;
        }

        return (long)r;
    }

    static double Arith(int op, double a, double b) => op switch
    {
        0 => a + b,
        1 => a * b,
        4 => a - b,
        5 => b - a,
        6 => a / b,
        7 => b / a,
        _ => a,
    };

    // ---- 80-bit conversion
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

    public static (ulong mant, ushort sexp) ToExtended(double d)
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

    double ReadExtended(uint a) => FromExtended(Mem.Read64(a), Mem.Read16(a + 8));
    void WriteExtended(uint a, double v)
    {
        var (m, e) = ToExtended(v);
        Mem.Write64(a, m);
        Mem.Write16(a + 8, e);
    }

    double ReadF32(uint a) => BitConverter.UInt32BitsToSingle(Mem.Read32(a));
    double ReadF64(uint a) => BitConverter.UInt64BitsToDouble(Mem.Read64(a));
    void WriteF32(uint a, double v) => Mem.Write32(a, BitConverter.SingleToUInt32Bits((float)v));
    void WriteF64(uint a, double v) => Mem.Write64(a, BitConverter.DoubleToUInt64Bits(v));

    ushort TagWord()
    {
        ushort tw = 0;
        for (int i = 0; i < 8; i++)
        {
            int tag;
            if (_stEmpty[i])
            {
                tag = 3;
            }
            else if (_st[i] == 0)
            {
                tag = 1;
            }
            else if (double.IsNaN(_st[i]) || double.IsInfinity(_st[i]))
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

    void SetTagWord(ushort tw)
    {
        for (int i = 0; i < 8; i++)
        {
            _stEmpty[i] = ((tw >> (i * 2)) & 3) == 3;
        }
    }

    void FInit()
    {
        FpuControl = 0x037F;
        _fswFlags = 0;
        _top = 0;
        for (int i = 0; i < 8; i++)
        {
            _stEmpty[i] = true;
            _st[i] = 0;
        }
    }

    void FStoreEnv(uint a)
    {
        Mem.Write32(a, FpuControl);
        Mem.Write32(a + 4, FpuStatus);
        Mem.Write32(a + 8, TagWord());
        for (uint i = 12; i < 28; i += 4)
        {
            Mem.Write32(a + i, 0);
        }
    }

    void FLoadEnv(uint a)
    {
        FpuControl = Mem.Read16(a);
        ushort sw = Mem.Read16(a + 4);
        _top = (sw >> 11) & 7;
        _fswFlags = (ushort)(sw & ~0x3800);
        SetTagWord(Mem.Read16(a + 8));
    }

    void FxSave(uint a)
    {
        Mem.Fill(a, 0, 512);
        Mem.Write16(a, FpuControl);
        Mem.Write16(a + 2, FpuStatus);
        byte ftw = 0;
        for (int i = 0; i < 8; i++)
        {
            if (!_stEmpty[i])
            {
                ftw |= (byte)(1 << i);
            }
        }

        Mem.Write8(a + 4, ftw);
        Mem.Write32(a + 24, Mxcsr);
        Mem.Write32(a + 28, 0xFFFF);
        for (int i = 0; i < 8; i++)
        {
            WriteExtended(a + 32 + (uint)i * 16, ST(i));
        }

        for (int i = 0; i < 8; i++)
        {
            Mem.Write(a + 160 + (uint)i * 16, Xmm(i));
        }
    }

    void FxRstor(uint a)
    {
        FpuControl = Mem.Read16(a);
        ushort sw = Mem.Read16(a + 2);
        _top = (sw >> 11) & 7;
        _fswFlags = (ushort)(sw & ~0x3800);
        byte ftw = Mem.Read8(a + 4);
        Mxcsr = Mem.Read32(a + 24);
        for (int i = 0; i < 8; i++)
        {
            ST(i) = ReadExtended(a + 32 + (uint)i * 16);
        }

        for (int i = 0; i < 8; i++)
        {
            _stEmpty[i] = (ftw & (1 << i)) == 0;
        }

        for (int i = 0; i < 8; i++)
        {
            Mem.Read(a + 160 + (uint)i * 16, Xmm(i));
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    void ExecuteFpu(byte op)
    {
        DecodeModRM();
        int reg = _reg;
        if (!_eIsReg)
        {
            uint a = _ea;
            switch (op)
            {
                case 0xD8: FMemArith(reg, ReadF32(a)); return;
                case 0xDC: FMemArith(reg, ReadF64(a)); return;
                case 0xDA: FMemArith(reg, (int)Mem.Read32(a)); return;
                case 0xDE: FMemArith(reg, (short)Mem.Read16(a)); return;
                case 0xD9:
                    switch (reg)
                    {
                        case 0: FpuPush(ReadF32(a)); return;
                        case 2: WriteF32(a, ST(0)); return;
                        case 3: WriteF32(a, FpuPop()); return;
                        case 4: FLoadEnv(a); return;
                        case 5: FpuControl = Mem.Read16(a); return;
                        case 6: FStoreEnv(a); return;
                        case 7: Mem.Write16(a, FpuControl); return;
                    }
                    break;
                case 0xDB:
                    switch (reg)
                    {
                        case 0: FpuPush((int)Mem.Read32(a)); return;
                        case 1: Mem.Write32(a, (uint)ToInt(FpuPop(), true, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 2: Mem.Write32(a, (uint)ToInt(ST(0), false, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 3: Mem.Write32(a, (uint)ToInt(FpuPop(), false, int.MinValue, int.MaxValue, int.MinValue)); return;
                        case 5: FpuPush(ReadExtended(a)); return;
                        case 7: WriteExtended(a, FpuPop()); return;
                    }
                    break;
                case 0xDD:
                    switch (reg)
                    {
                        case 0: FpuPush(ReadF64(a)); return;
                        case 1: Mem.Write64(a, (ulong)ToInt(FpuPop(), true, long.MinValue, long.MaxValue, long.MinValue)); return;
                        case 2: WriteF64(a, ST(0)); return;
                        case 3: WriteF64(a, FpuPop()); return;
                        case 4:
                            {
                                FLoadEnv(a);
                                for (int k = 0; k < 8; k++)
                                {
                                    ST(k) = ReadExtended(a + 28 + (uint)k * 10);
                                }

                                return;
                            }
                        case 6:
                            {
                                FStoreEnv(a);
                                for (int k = 0; k < 8; k++)
                                {
                                    WriteExtended(a + 28 + (uint)k * 10, ST(k));
                                }

                                FInit();
                                return;
                            }
                        case 7: Mem.Write16(a, FpuStatus); return;
                    }
                    break;
                case 0xDF:
                    switch (reg)
                    {
                        case 0: FpuPush((short)Mem.Read16(a)); return;
                        case 1: Mem.Write16(a, (ushort)ToInt(FpuPop(), true, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 2: Mem.Write16(a, (ushort)ToInt(ST(0), false, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 3: Mem.Write16(a, (ushort)ToInt(FpuPop(), false, short.MinValue, short.MaxValue, short.MinValue)); return;
                        case 5: FpuPush((long)Mem.Read64(a)); return;
                        case 7: Mem.Write64(a, (ulong)ToInt(FpuPop(), false, long.MinValue, long.MaxValue, long.MinValue)); return;
                    }
                    break;
            }
            throw Illegal("x87");
        }

        int i = _rm;
        switch (op)
        {
            case 0xD8:
                if (reg == 2)
                {
                    FCompare(ST(0), ST(i));
                    return;
                }
                if (reg == 3)
                {
                    FCompare(ST(0), ST(i));
                    FpuPop();
                    return;
                }
                ST(0) = Arith(reg, ST(0), ST(i));
                return;
            case 0xDC:
            case 0xDE:
                {
                    if (reg == 2 || reg == 3)
                    {
                        if (op == 0xDE && reg == 3 && i == 1)
                        {
                            FCompare(ST(0), ST(1));
                            FpuPop();
                            FpuPop();
                            return;
                        } // FCOMPP
                        FCompare(ST(0), ST(i));
                        if (reg == 3)
                        {
                            FpuPop();
                        }

                        return;
                    }
                    int r2 = reg switch { 4 => 5, 5 => 4, 6 => 7, 7 => 6, _ => reg };
                    ST(i) = Arith(r2, ST(i), ST(0));
                    if (op == 0xDE)
                    {
                        FpuPop();
                    }

                    return;
                }
            case 0xD9:
                switch (reg)
                {
                    case 0:
                        {
                            double v = ST(i);
                            FpuPush(v);
                            return;
                        }
                    case 1: (ST(0), ST(i)) = (ST(i), ST(0)); return;
                    case 2: return; // FNOP
                    case 3:
                        {
                            double v = ST(0);
                            ST(i) = v;
                            FpuPop();
                            return;
                        }
                }
                switch (0xC0 | (reg << 3) | i)
                {
                    case 0xE0: ST(0) = -ST(0); return;
                    case 0xE1: ST(0) = Math.Abs(ST(0)); return;
                    case 0xE4: FCompare(ST(0), 0.0); return;
                    case 0xE5: Fxam(); return;
                    case 0xE8: FpuPush(1.0); return;
                    case 0xE9: FpuPush(Math.Log2(10)); return;
                    case 0xEA: FpuPush(Math.Log2(Math.E)); return;
                    case 0xEB: FpuPush(Math.PI); return;
                    case 0xEC: FpuPush(Math.Log10(2)); return;
                    case 0xED: FpuPush(Math.Log(2)); return;
                    case 0xEE: FpuPush(0.0); return;
                    case 0xF0: ST(0) = Math.Pow(2, ST(0)) - 1; return;
                    case 0xF1:
                        {
                            double x = FpuPop();
                            ST(0) = ST(0) * Math.Log2(x);
                            return;
                        }
                    case 0xF2: ST(0) = Math.Tan(ST(0)); FpuPush(1.0); SetCC(false, false, false, false); return;
                    case 0xF3:
                        {
                            double x = FpuPop();
                            ST(0) = Math.Atan2(ST(0), x);
                            return;
                        }
                    case 0xF4:
                        {
                            double v = ST(0);
                            if (v == 0)
                            {
                                ST(0) = double.NegativeInfinity;
                                FpuPush(v);
                                return;
                            }
                            int e = Math.ILogB(v);
                            ST(0) = e;
                            FpuPush(Math.ScaleB(v, -e));
                            return;
                        }
                    case 0xF5:
                    case 0xF8:
                        {
                            double a = ST(0), b = ST(1);
                            double q = Math.Truncate(a / b);
                            ST(0) = (reg << 3 | i) == 0x35 ? Math.IEEERemainder(a, b) : a % b;
                            long qi = double.IsFinite(q) ? (long)Math.Abs(q) : 0;
                            SetCC((qi & 4) != 0, (qi & 1) != 0, false, (qi & 2) != 0);
                            return;
                        }
                    case 0xF6: _top = (_top - 1) & 7; return;
                    case 0xF7: _top = (_top + 1) & 7; return;
                    case 0xF9:
                        {
                            double x = FpuPop();
                            ST(0) = ST(0) * Math.Log2(x + 1);
                            return;
                        }
                    case 0xFA: ST(0) = Math.Sqrt(ST(0)); return;
                    case 0xFB:
                        {
                            double v = ST(0);
                            ST(0) = Math.Sin(v);
                            FpuPush(Math.Cos(v));
                            SetCC(false, false, false, false);
                            return;
                        }
                    case 0xFC: ST(0) = RoundByControl(ST(0)); return;
                    case 0xFD: ST(0) = Math.ScaleB(ST(0), (int)Math.Truncate(ST(1))); return;
                    case 0xFE: ST(0) = Math.Sin(ST(0)); SetCC(false, false, false, false); return;
                    case 0xFF: ST(0) = Math.Cos(ST(0)); SetCC(false, false, false, false); return;
                }
                break;
            case 0xDA:
                switch (reg)
                {
                    case 0:
                        if (CF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 1:
                        if (ZF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 2:
                        if (CF || ZF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 3:
                        if (PF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 5:
                        if (i == 1)
                        {
                            FCompare(ST(0), ST(1));
                            FpuPop();
                            FpuPop();
                            return;
                        }
                        break;
                }
                break;
            case 0xDB:
                switch (reg)
                {
                    case 0:
                        if (!CF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 1:
                        if (!ZF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 2:
                        if (!CF && !ZF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 3:
                        if (!PF)
                        {
                            ST(0) = ST(i);
                        }
                        return;
                    case 4:
                        if (i == 2)
                        {
                            _fswFlags &= 0x7F00;
                            return;
                        } // FNCLEX
                        if (i == 3)
                        {
                            FInit();
                            return;
                        }
                        return; // FENI/FDISI/FSETPM: NOP
                    case 5: case 6: FCompareEflags(ST(0), ST(i)); return; // FUCOMI / FCOMI
                }
                break;
            case 0xDD:
                switch (reg)
                {
                    case 0: _stEmpty[(_top + i) & 7] = true; return; // FFREE
                    case 2: ST(i) = ST(0); return;
                    case 3: ST(i) = ST(0); FpuPop(); return;
                    case 4: FCompare(ST(0), ST(i)); return;
                    case 5: FCompare(ST(0), ST(i)); FpuPop(); return;
                }
                break;
            case 0xDF:
                switch (reg)
                {
                    case 4:
                        if (i == 0)
                        {
                            SetReg(EAX, 2, FpuStatus);
                            return;
                        }
                        break;
                    case 5: case 6: FCompareEflags(ST(0), ST(i)); FpuPop(); return; // FUCOMIP / FCOMIP
                    case 0: _stEmpty[(_top + i) & 7] = true; FpuPop(); return; // FFREEP
                }
                break;
        }
        throw Illegal("x87");
    }

    void FMemArith(int reg, double m)
    {
        if (reg == 2)
        {
            FCompare(ST(0), m);
            return;
        }
        if (reg == 3)
        {
            FCompare(ST(0), m);
            FpuPop();
            return;
        }
        ST(0) = Arith(reg, ST(0), m);
    }

    void Fxam()
    {
        double v = ST(0);
        bool neg = double.IsNegative(v);
        if (_stEmpty[_top])
        {
            SetCC(true, neg, false, true);
        }
        else if (double.IsNaN(v))
        {
            SetCC(true, neg, false, false);
        }
        else if (double.IsInfinity(v))
        {
            SetCC(true, neg, true, false);
        }
        else if (v == 0)
        {
            SetCC(false, neg, false, true);
        }
        else if (double.IsSubnormal(v))
        {
            SetCC(false, neg, true, true);
        }
        else
        {
            SetCC(false, neg, true, false);
        }
    }
}
