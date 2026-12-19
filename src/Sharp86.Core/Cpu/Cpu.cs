using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Sharp86.Core;

namespace Sharp86.Cpu;

/// <summary>A CPU exception raised by guest code (translated into a Windows SEH exception).</summary>
public sealed class GuestException(uint code, string message, params uint[] info) : Exception(message)
{
    public uint Code { get; } = code;
    public uint[] Info { get; } = info;

    public const uint AccessViolation = 0xC0000005;
    public const uint IllegalInstruction = 0xC000001D;
    public const uint PrivilegedInstruction = 0xC0000096;
    public const uint IntDivideByZero = 0xC0000094;
    public const uint IntOverflow = 0xC0000095;
    public const uint Breakpoint = 0x80000003;
    public const uint StackOverflow = 0xC00000FD;
}

/// <summary>
/// Interpreter for the 32-bit x86 instruction set (i686 + x87 + SSE/SSE2), protected mode, flat memory model.
/// FS points to the TEB as on Windows.
/// </summary>
public sealed partial class X86Cpu
{
    public unsafe X86Cpu(Memory mem)
    {
        this.Mem = mem;
        this.memBase = mem.Base;
        mem.Unmapped += (_, _) => this.DropCodePage();
    }

    public const int EAX = 0;
    public const int ECX = 1;
    public const int EDX = 2;
    public const int EBX = 3;
    public const int ESP = 4;
    public const int EBP = 5;
    public const int ESI = 6;
    public const int EDI = 7;
    public static readonly string[] RegNames = ["EAX", "ECX", "EDX", "EBX", "ESP", "EBP", "ESI", "EDI"];

    public readonly uint[] R = new uint[8];

    /// <summary>Register access without a bounds check (r is always 0..7).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref uint Reg(int r) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(this.R), r);

    public uint Eip;
    public bool DF;
    public bool TF;
    public bool IF = true;
    public bool AC;
    public bool ID;

    // ---- Lazy arithmetic flags ----
    // CF, PF, AF, ZF, SF and OF are computed only when they are read. An ALU operation records its operands and
    // result; bits in lazy say which flags still come from that record, the others are stored in fv.
    private const uint FC = 0x1;
    private const uint FP = 0x4;
    private const uint FA = 0x10;
    private const uint FZ = 0x40;
    private const uint FS = 0x80;
    private const uint FO = 0x800;
    private const uint AllArith = FC | FP | FA | FZ | FS | FO;
    private const int LAdd = 0;
    private const int LSub = 1;
    private const int LLogic = 2;
    private uint fv;
    private uint lazy;
    private int lop;
    private uint la;
    private uint lb;
    private uint lc;
    private uint lr;
    private uint lmask;
    private uint lsign;

    public bool CF
    {
        get
        {
            return (this.lazy & FC) != 0 ? this.LazyCF() : (this.fv & FC) != 0;
        }

        set
        {
            this.lazy &= ~FC;
            this.fv = (this.fv & ~FC) | (value ? FC : 0);
        }
    }

    public bool PF
    {
        get
        {
            return (this.lazy & FP) != 0 ? Parity[this.lr & 0xFF] : (this.fv & FP) != 0;
        }

        set
        {
            this.lazy &= ~FP;
            this.fv = (this.fv & ~FP) | (value ? FP : 0);
        }
    }

    public bool AF
    {
        get
        {
            return (this.lazy & FA) != 0 ? this.LazyAF() : (this.fv & FA) != 0;
        }

        set
        {
            this.lazy &= ~FA;
            this.fv = (this.fv & ~FA) | (value ? FA : 0);
        }
    }

    public bool ZF
    {
        get
        {
            return (this.lazy & FZ) != 0 ? this.lr == 0 : (this.fv & FZ) != 0;
        }

        set
        {
            this.lazy &= ~FZ;
            this.fv = (this.fv & ~FZ) | (value ? FZ : 0);
        }
    }

    public bool SF
    {
        get
        {
            return (this.lazy & FS) != 0 ? (this.lr & this.lsign) != 0 : (this.fv & FS) != 0;
        }

        set
        {
            this.lazy &= ~FS;
            this.fv = (this.fv & ~FS) | (value ? FS : 0);
        }
    }

    public bool OF
    {
        get
        {
            return (this.lazy & FO) != 0 ? this.LazyOF() : (this.fv & FO) != 0;
        }

        set
        {
            this.lazy &= ~FO;
            this.fv = (this.fv & ~FO) | (value ? FO : 0);
        }
    }

    private bool LazyCF() => this.lop switch
    {
        LAdd => (ulong)this.la + this.lb + this.lc > this.lmask,
        LSub => (ulong)this.la < (ulong)this.lb + this.lc,
        _ => false,
    };

    private bool LazyOF() => this.lop switch
    {
        LAdd => ((this.la ^ this.lr) & (this.lb ^ this.lr) & this.lsign) != 0,
        LSub => ((this.la ^ this.lb) & (this.la ^ this.lr) & this.lsign) != 0,
        _ => false,
    };

    private bool LazyAF() => this.lop != LLogic && ((this.la ^ this.lb ^ this.lr) & 0x10) != 0;

    /// <summary>Stores the lazily computed value of the given flags, so the record can be reused.</summary>
    private void Materialize(uint flags)
    {
        flags &= this.lazy;
        if (flags == 0)
        {
            return;
        }

        uint v = 0;
        if ((flags & FC) != 0 && this.LazyCF())
        {
            v |= FC;
        }

        if ((flags & FA) != 0 && this.LazyAF())
        {
            v |= FA;
        }

        if ((flags & FO) != 0 && this.LazyOF())
        {
            v |= FO;
        }

        if ((flags & FP) != 0 && Parity[this.lr & 0xFF])
        {
            v |= FP;
        }

        if ((flags & FZ) != 0 && this.lr == 0)
        {
            v |= FZ;
        }

        if ((flags & FS) != 0 && (this.lr & this.lsign) != 0)
        {
            v |= FS;
        }

        this.fv = (this.fv & ~flags) | v;
        this.lazy &= ~flags;
    }

    public uint FsBase;
    public uint GsBase;
    public readonly Memory Mem;
    private readonly unsafe byte* memBase; // Mem.Base: host address of guest address 0
    public ulong InstructionCount;

    /// <summary>Dynamic recompiler (null = interpret everything).</summary>
    public Jit.BlockJit? Jit;

    public uint InstrStart { get; internal set; }

    // Decoding state of the current instruction
    private uint seg;          // segment base from prefix (only FS/GS != 0)
    private bool opSize;       // 0x66
    private int rep;           // 0, 0xF2, 0xF3
    private int reg;
    private int rm;
    private uint ea;
    private bool eIsReg;

    private static readonly bool[] Parity = BuildParity();

    private static bool[] BuildParity()
    {
        var p = new bool[256];
        for (int i = 0; i < 256; i++)
        {
            p[i] = (System.Numerics.BitOperations.PopCount((uint)i) & 1) == 0;
        }

        return p;
    }

    /// <summary>1 for the instruction prefix bytes.</summary>
    private static ReadOnlySpan<byte> IsPrefix =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    ];

    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public uint Eflags
    {
        get
        {
            uint f = 2;
            if (this.CF)
            {
                f |= 1;
            }

            if (this.PF)
            {
                f |= 4;
            }

            if (this.AF)
            {
                f |= 0x10;
            }

            if (this.ZF)
            {
                f |= 0x40;
            }

            if (this.SF)
            {
                f |= 0x80;
            }

            if (this.TF)
            {
                f |= 0x100;
            }

            if (this.IF)
            {
                f |= 0x200;
            }

            if (this.DF)
            {
                f |= 0x400;
            }

            if (this.OF)
            {
                f |= 0x800;
            }

            if (this.AC)
            {
                f |= 0x40000;
            }

            if (this.ID)
            {
                f |= 0x200000;
            }

            return f;
        }

        set
        {
            this.CF = (value & 1) != 0;
            this.PF = (value & 4) != 0;
            this.AF = (value & 0x10) != 0;
            this.ZF = (value & 0x40) != 0;
            this.SF = (value & 0x80) != 0;
            this.TF = (value & 0x100) != 0;
            this.DF = (value & 0x400) != 0;
            this.OF = (value & 0x800) != 0;
            this.AC = (value & 0x40000) != 0;
            this.ID = (value & 0x200000) != 0;
        }
    }

    // ------------------------------------------------------------------ Helpers

    // Page of the code being executed: while EIP stays inside it, instructions are read directly from host memory.
    private uint codePageBase = 1; // never equal to a page base = invalid

    private void DropCodePage() => this.codePageBase = 1;

    private unsafe void LoadCodePage(uint eip)
    {
        if (!this.Mem.IsMapped(eip))
        {
            this.Mem.Read8(eip); // raises MemoryFault
        }

        this.codePageBase = eip & ~0xFFFu;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe byte Fetch8()
    {
        uint eip = this.Eip;
        if ((eip & ~0xFFFu) != this.codePageBase)
        {
            this.LoadCodePage(eip);
        }

        this.Eip = eip + 1;
        return this.memBase[eip];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe ushort Fetch16()
    {
        uint eip = this.Eip;
        if ((eip & 0xFFF) <= 0xFFE && (eip & ~0xFFFu) == this.codePageBase)
        {
            this.Eip = eip + 2;
            return *(ushort*)(this.memBase + eip);
        }

        var v = this.Mem.Read16(eip);
        this.Eip = eip + 2;
        return v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe uint Fetch32()
    {
        uint eip = this.Eip;
        if ((eip & 0xFFF) <= 0xFFC && (eip & ~0xFFFu) == this.codePageBase)
        {
            this.Eip = eip + 4;
            return *(uint*)(this.memBase + eip);
        }

        var v = this.Mem.Read32(eip);
        this.Eip = eip + 4;
        return v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint FetchImm(int size) => size == 1 ? this.Fetch8() : size == 2 ? this.Fetch16() : this.Fetch32();

    private int OS => this.opSize ? 2 : 4;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Mask(int s) => s == 4 ? 0xFFFFFFFFu : s == 2 ? 0xFFFFu : 0xFFu;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Sign(int s) => s == 4 ? 0x80000000u : s == 2 ? 0x8000u : 0x80u;

    private static int SignExtend(uint v, int s) => s == 4 ? (int)v : s == 2 ? (short)v : (sbyte)v;

    public void Push32(uint v)
    {
        this.R[ESP] -= 4;
        this.Mem.Write32(this.R[ESP], v);
    }

    public uint Pop32()
    {
        uint v = this.Mem.Read32(this.R[ESP]);
        this.R[ESP] += 4;
        return v;
    }

    private void Push16(ushort v)
    {
        this.R[ESP] -= 2;
        this.Mem.Write16(this.R[ESP], v);
    }

    private ushort Pop16()
    {
        ushort v = this.Mem.Read16(this.R[ESP]);
        this.R[ESP] += 2;
        return v;
    }

    private void PushOS(uint v)
    {
        if (this.opSize)
        {
            this.Push16((ushort)v);
        }
        else
        {
            this.Push32(v);
        }
    }

    private uint PopOS() => this.opSize ? this.Pop16() : this.Pop32();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetReg(int r, int size) => size switch
    {
        4 => this.Reg(r),
        2 => this.Reg(r) & 0xFFFF,
        _ => r < 4 ? this.Reg(r) & 0xFF : (this.Reg(r - 4) >> 8) & 0xFF,
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetReg(int r, int size, uint v)
    {
        switch (size)
        {
            case 4: this.Reg(r) = v; break;
            case 2: this.Reg(r) = (this.Reg(r) & 0xFFFF0000) | (v & 0xFFFF); break;
            default:
                if (r < 4)
                {
                    this.Reg(r) = (this.Reg(r) & 0xFFFFFF00) | (v & 0xFF);
                }
                else
                {
                    this.Reg(r - 4) = (this.Reg(r - 4) & 0xFFFF00FF) | ((v & 0xFF) << 8);
                }

                break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint ReadMem(uint a, int size) => size == 4 ? this.Mem.Read32(a) : size == 2 ? this.Mem.Read16(a) : this.Mem.Read8(a);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteMem(uint a, int size, uint v)
    {
        if (size == 4)
        {
            this.Mem.Write32(a, v);
        }
        else if (size == 2)
        {
            this.Mem.Write16(a, (ushort)v);
        }
        else
        {
            this.Mem.Write8(a, (byte)v);
        }
    }

    private void DecodeModRM() => this.DecodeModRMInline();

    /// <summary>Decodes ModRM/SIB/displacement into reg, rm, eIsReg and ea (inlined into the fast paths).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void DecodeModRMInline()
    {
        int b = this.Fetch8();
        int mod = b >> 6, rm = b & 7;
        this.reg = (b >> 3) & 7;
        this.rm = rm;
        if (mod == 3)
        {
            this.eIsReg = true;
            return;
        }

        this.eIsReg = false;
        uint a;
        if (rm == 4)
        {
            int sib = this.Fetch8();
            int idx = (sib >> 3) & 7, bas = sib & 7;
            a = idx == 4 ? 0 : this.Reg(idx) << (sib >> 6);
            if (bas == 5 && mod == 0)
            {
                a += this.Fetch32();
            }
            else
            {
                a += this.Reg(bas);
            }
        }
        else if (rm == 5 && mod == 0)
        {
            this.ea = this.Fetch32() + this.seg;
            return;
        }
        else
        {
            a = this.Reg(rm);
        }

        if (mod == 1)
        {
            a += (uint)(sbyte)this.Fetch8();
        }
        else if (mod == 2)
        {
            a += this.Fetch32();
        }

        this.ea = a + this.seg;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint ReadE(int size) => this.eIsReg ? this.GetReg(this.rm, size) : this.ReadMem(this.ea, size);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteE(int size, uint v)
    {
        if (this.eIsReg)
        {
            this.SetReg(this.rm, size, v);
        }
        else
        {
            this.WriteMem(this.ea, size, v);
        }
    }

    private void RequireMem()
    {
        if (this.eIsReg)
        {
            throw this.Illegal();
        }
    }

    private GuestException Illegal(string? what = null)
    {
        this.Eip = this.InstrStart;
        var bytes = new List<string>();
        try
        {
            for (int i = 0; i < 8; i++)
            {
                bytes.Add(this.Mem.Read8(this.InstrStart + (uint)i).ToString("X2"));
            }
        }
        catch (MemoryFault) { }
        return new GuestException(
            GuestException.IllegalInstruction,
            $"Unsupported/invalid instruction at 0x{this.InstrStart:X8}: {string.Join(' ', bytes)}{(what != null ? " (" + what + ")" : string.Empty)}");
    }

    // ------------------------------------------------------------------ Flags & ALU

    /// <summary>Sets ZF, SF and PF from a result (the other flags keep their values).</summary>
    private void SetSZP(uint res, int size)
    {
        this.Materialize(FC | FA | FO);
        this.lr = res & Mask(size);
        this.lsign = Sign(size);
        this.lazy |= FZ | FS | FP;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint Add(uint a, uint b, uint c, int size)
    {
        uint m = Mask(size);
        a &= m;
        b &= m;
        uint res = (a + b + c) & m;
        this.lop = LAdd;
        this.la = a;
        this.lb = b;
        this.lc = c;
        this.lr = res;
        this.lmask = m;
        this.lsign = Sign(size);
        this.lazy = AllArith;
        return res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint Sub(uint a, uint b, uint c, int size)
    {
        uint m = Mask(size);
        a &= m;
        b &= m;
        uint res = (a - b - c) & m;
        this.lop = LSub;
        this.la = a;
        this.lb = b;
        this.lc = c;
        this.lr = res;
        this.lmask = m;
        this.lsign = Sign(size);
        this.lazy = AllArith;
        return res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint Logic(uint res, int size)
    {
        uint m = Mask(size);
        res &= m;
        this.lop = LLogic;
        this.lr = res;
        this.lmask = m;
        this.lsign = Sign(size);
        this.lazy = AllArith;
        return res;
    }

    private uint Alu(int op, uint a, uint b, int size) => op switch
    {
        0 => this.Add(a, b, 0, size),
        1 => this.Logic(a | b, size),
        2 => this.Add(a, b, this.CF ? 1u : 0u, size),
        3 => this.Sub(a, b, this.CF ? 1u : 0u, size),
        4 => this.Logic(a & b, size),
        5 => this.Sub(a, b, 0, size),
        6 => this.Logic(a ^ b, size),
        _ => this.Sub(a, b, 0, size), // CMP
    };

    private uint Inc(uint v, int size)
    {
        bool c = this.CF;
        var r = this.Add(v, 1, 0, size);
        this.CF = c;
        return r;
    }

    private uint Dec(uint v, int size)
    {
        bool c = this.CF;
        var r = this.Sub(v, 1, 0, size);
        this.CF = c;
        return r;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Cond(int cc)
    {
        bool r = (cc >> 1) switch
        {
            0 => this.OF,
            1 => this.CF,
            2 => this.ZF,
            3 => this.CF || this.ZF,
            4 => this.SF,
            5 => this.PF,
            6 => this.SF != this.OF,
            _ => this.ZF || this.SF != this.OF,
        };
        return (cc & 1) != 0 ? !r : r;
    }

    private uint Shift(int op, uint v, int count, int size)
    {
        count &= 0x1F;
        uint m = Mask(size), sb = Sign(size);
        int bits = size * 8;
        v &= m;
        if (count == 0)
        {
            return v;
        }

        uint r;
        switch (op)
        {
            case 0: // ROL
                {
                    int c = count % bits;
                    r = c == 0 ? v : ((v << c) | (v >> (bits - c))) & m;
                    this.CF = (r & 1) != 0;
                    this.OF = ((r & sb) != 0) ^ this.CF;
                    return r;
                }

            case 1: // ROR
                {
                    int c = count % bits;
                    r = c == 0 ? v : ((v >> c) | (v << (bits - c))) & m;
                    this.CF = (r & sb) != 0;
                    this.OF = ((r & sb) != 0) ^ ((r & (sb >> 1)) != 0);
                    return r;
                }

            case 2: // RCL
                {
                    int c = count % (bits + 1);
                    r = v;
                    bool cf = this.CF;
                    for (int i = 0; i < c; i++)
                    {
                        bool n = (r & sb) != 0;
                        r = ((r << 1) | (cf ? 1u : 0u)) & m;
                        cf = n;
                    }

                    this.CF = cf;
                    this.OF = ((r & sb) != 0) ^ this.CF;
                    return r;
                }

            case 3: // RCR
                {
                    int c = count % (bits + 1);
                    r = v;
                    bool cf = this.CF;
                    this.OF = ((r & sb) != 0) ^ cf;
                    for (int i = 0; i < c; i++)
                    {
                        bool n = (r & 1) != 0;
                        r = (r >> 1) | (cf ? sb : 0);
                        cf = n;
                    }

                    this.CF = cf;
                    return r;
                }

            case 4:
            case 6: // SHL/SAL
                r = count < bits ? (v << count) & m : 0;
                this.CF = count <= bits && ((v >> (bits - count)) & 1) != 0;
                this.OF = ((r & sb) != 0) ^ this.CF;
                this.AF = false;
                this.SetSZP(r, size);
                return r;
            case 5: // SHR
                r = count < bits ? v >> count : 0;
                this.CF = count <= bits && ((v >> (count - 1)) & 1) != 0;
                this.OF = (v & sb) != 0;
                this.AF = false;
                this.SetSZP(r, size);
                return r;
            default: // SAR
                {
                    int sv = SignExtend(v, size);
                    r = (uint)(sv >> Math.Min(count, 31)) & m;
                    this.CF = ((sv >> Math.Min(count - 1, 31)) & 1) != 0;
                    this.OF = false;
                    this.AF = false;
                    this.SetSZP(r, size);
                    return r;
                }
        }
    }

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 8; i++)
        {
            sb.Append($"{RegNames[i]}={this.R[i]:X8} ");
        }

        sb.Append($"EIP={this.Eip:X8} EFL={this.Eflags:X8}");
        return sb.ToString();
    }

    /// <summary>Executes exactly one instruction.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Step()
    {
        this.InstrStart = this.Eip;
        this.seg = 0;
        this.opSize = false;
        this.rep = 0;
        byte op;
        while (true)
        {
            op = this.Fetch8();
            if (IsPrefix[op] == 0)
            {
                break;
            }

            switch (op)
            {
                case 0x66: this.opSize = true; continue;
                case 0xF2: case 0xF3: this.rep = op; continue;
                case 0xF0: continue; // LOCK – irrelevant when single-threaded
                case 0x64: this.seg = this.FsBase; continue;
                case 0x65: this.seg = this.GsBase; continue;
                case 0x26: case 0x2E: case 0x36: case 0x3E: continue;
                case 0x67: throw this.Illegal("16-bit addressing");
            }

            break;
        }

        if (this.opSize || this.rep != 0 || !this.ExecuteFast(op))
        {
            this.Execute(op);
        }
    }

    /// <summary>Runs at most <paramref name="count"/> instructions while EIP stays below <paramref name="limit"/>.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)] // keeps the hot loop out of the caller's (OSR) code
    public void Run(uint limit, int count)
    {
        if (this.Jit != null)
        {
            this.Jit.Run(limit, count);
            return;
        }

        int n = 0;
        try
        {
            while (n < count && this.Eip < limit)
            {
                this.Step();
                n++;
            }
        }
        finally
        {
            this.InstructionCount += (ulong)n;
        }
    }

    // ---- Helpers called by compiled blocks (Jit/BlockCompiler.cs) on their slow paths ----

    internal bool SmcHit; // set when a write hit a page with compiled code

    internal uint JitRead8(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read8(a);
    }

    internal uint JitRead16(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read16(a);
    }

    internal uint JitRead32(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read32(a);
    }

    internal bool JitWrite8(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write8(a, (byte)v);
        return this.SmcHit;
    }

    internal bool JitWrite16(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write16(a, (ushort)v);
        return this.SmcHit;
    }

    internal bool JitWrite32(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write32(a, v);
        return this.SmcHit;
    }

    internal uint JitShift(int op, uint v, int count, int size) => this.Shift(op, v, count, size);

    internal uint JitIMul(uint a, uint b) => this.IMul2((int)a, (int)b, 4);

    internal uint JitInc(uint v, int size) => this.Inc(v, size);

    internal uint JitDec(uint v, int size) => this.Dec(v, size);

    internal bool JitCond(int cc) => this.Cond(cc);

    internal void JitXmmMove(int dst, int src) => this.Xmm(src).CopyTo(this.Xmm(dst));

    internal void JitXmmLoad(uint a, int reg, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.Mem.Read(a, this.Xmm(reg));
    }

    internal bool JitXmmStore(uint a, int reg, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write(a, this.Xmm(reg));
        return this.SmcHit;
    }

    internal uint JitCarry() => this.CF ? 1u : 0u;

    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // called from compiled code: no slow warm-up phase
    internal void JitStep(uint at)
    {
        this.Eip = at;
        this.Step();
    }
}
