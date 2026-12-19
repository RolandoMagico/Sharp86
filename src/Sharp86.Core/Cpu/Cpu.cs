using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Sharp86.Core;

namespace Sharp86.Cpu;

/// <summary>A CPU exception raised by guest code (translated into a Windows SEH exception).</summary>
/// <param name="code">Exception code (NTSTATUS).</param>
/// <param name="message">Description for the log.</param>
/// <param name="info">Additional parameters of the exception.</param>
public sealed class GuestException(uint code, string message, params uint[] info) : Exception(message)
{
    /// <summary>Access to an address that is not mapped.</summary>
    public const uint AccessViolation = 0xC0000005;

    /// <summary>Invalid or unsupported instruction.</summary>
    public const uint IllegalInstruction = 0xC000001D;

    /// <summary>Instruction that is only allowed in kernel mode.</summary>
    public const uint PrivilegedInstruction = 0xC0000096;

    /// <summary>Integer division by zero.</summary>
    public const uint IntDivideByZero = 0xC0000094;

    /// <summary>The quotient of an integer division does not fit into the target register.</summary>
    public const uint IntOverflow = 0xC0000095;

    /// <summary>Breakpoint (INT3).</summary>
    public const uint Breakpoint = 0x80000003;

    /// <summary>The stack is used up.</summary>
    public const uint StackOverflow = 0xC00000FD;

    /// <summary>Gets the exception code (an NTSTATUS value such as <see cref="AccessViolation"/>).</summary>
    public uint Code { get; } = code;

    /// <summary>Gets the additional parameters (ExceptionInformation of the EXCEPTION_RECORD).</summary>
    public uint[] Info { get; } = info;
}

/// <summary>
/// Interpreter for the 32-bit x86 instruction set (i686 + x87 + SSE/SSE2), protected mode, flat memory model.
/// FS points to the TEB as on Windows.
/// </summary>
public sealed partial class X86Cpu
{
    /// <summary>Index of EAX in <see cref="R"/>.</summary>
    public const int EAX = 0;

    /// <summary>Index of ECX in <see cref="R"/>.</summary>
    public const int ECX = 1;

    /// <summary>Index of EDX in <see cref="R"/>.</summary>
    public const int EDX = 2;

    /// <summary>Index of EBX in <see cref="R"/>.</summary>
    public const int EBX = 3;

    /// <summary>Index of ESP in <see cref="R"/>.</summary>
    public const int ESP = 4;

    /// <summary>Index of EBP in <see cref="R"/>.</summary>
    public const int EBP = 5;

    /// <summary>Index of ESI in <see cref="R"/>.</summary>
    public const int ESI = 6;

    /// <summary>Index of EDI in <see cref="R"/>.</summary>
    public const int EDI = 7;

    /// <summary>Names of the general registers in the order of their index.</summary>
    public static readonly string[] RegNames = ["EAX", "ECX", "EDX", "EBX", "ESP", "EBP", "ESI", "EDI"];

    /// <summary>The eight general registers (index: <see cref="EAX"/> … <see cref="EDI"/>).</summary>
    public readonly uint[] R = new uint[8];

    /// <summary>Instruction pointer: address of the next instruction.</summary>
    public uint Eip;

    /// <summary>Direction flag: string instructions run towards lower addresses.</summary>
    public bool DF;

    /// <summary>Trap flag (only stored, no single-step exceptions).</summary>
    public bool TF;

    /// <summary>Interrupt flag (only stored).</summary>
    public bool IF = true;

    /// <summary>Alignment check flag (only stored).</summary>
    public bool AC;

    /// <summary>ID flag: programs toggle it to find out whether CPUID exists.</summary>
    public bool ID;

    /// <summary>Base address of the FS segment (the TEB).</summary>
    public uint FsBase;

    /// <summary>Base address of the GS segment.</summary>
    public uint GsBase;

    /// <summary>The guest memory.</summary>
    public readonly Memory Mem;

    /// <summary>Number of instructions executed so far.</summary>
    public ulong InstructionCount;

    /// <summary>Dynamic recompiler (null = interpret everything).</summary>
    public Jit.BlockJit? Jit;

    /// <summary>Set when a write hit a page with compiled code.</summary>
    internal bool SmcHit;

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

    private readonly unsafe byte* memBase; // Mem.Base: host address of guest address 0

    // Decoding state of the current instruction
    private uint seg;          // segment base from prefix (only FS/GS != 0)
    private bool opSize;       // 0x66
    private int rep;           // 0, 0xF2, 0xF3
    private int reg;
    private int rm;
    private uint ea;
    private bool eIsReg;

    private static readonly bool[] Parity = BuildParity();

    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    // Page of the code being executed: while EIP stays inside it, instructions are read directly from host memory.
    private uint codePageBase = 1; // never equal to a page base = invalid

    /// <summary>Initializes a new instance of the <see cref="X86Cpu"/> class that runs code from the given memory.</summary>
    /// <param name="mem">The guest memory.</param>
    public unsafe X86Cpu(Memory mem)
    {
        this.Mem = mem;
        this.memBase = mem.Base;
        mem.Unmapped += (_, _) => this.DropCodePage();
    }

    /// <summary>Gets or sets a value indicating whether the carry flag is set.</summary>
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

    /// <summary>Gets or sets a value indicating whether the parity flag is set (even number of one bits in the low byte).</summary>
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

    /// <summary>Gets or sets a value indicating whether the auxiliary carry flag is set (carry out of bit 3).</summary>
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

    /// <summary>Gets or sets a value indicating whether the zero flag is set.</summary>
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

    /// <summary>Gets or sets a value indicating whether the sign flag is set.</summary>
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

    /// <summary>Gets or sets a value indicating whether the overflow flag is set.</summary>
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

    /// <summary>Gets the address of the instruction being executed (for exceptions).</summary>
    public uint InstrStart { get; internal set; }

    /// <summary>Gets or sets the complete EFLAGS register.</summary>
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

    private int OS => this.opSize ? 2 : 4;

    // ------------------------------------------------------------------ Helpers

    /// <summary>Pushes a 32-bit value onto the stack.</summary>
    /// <param name="v">The value.</param>
    public void Push32(uint v)
    {
        this.R[ESP] -= 4;
        this.Mem.Write32(this.R[ESP], v);
    }

    /// <summary>Pops a 32-bit value from the stack.</summary>
    /// <returns>The value.</returns>
    public uint Pop32()
    {
        uint v = this.Mem.Read32(this.R[ESP]);
        this.R[ESP] += 4;
        return v;
    }

    /// <summary>Reads a register with 1, 2 or 4 bytes; for one byte the indexes 4..7 are AH, CH, DH and BH.</summary>
    /// <param name="r">Index of the register.</param>
    /// <param name="size">Operand size in bytes (1, 2 or 4).</param>
    /// <returns>The value, zero-extended to 32 bits.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetReg(int r, int size) => size switch
    {
        4 => this.Reg(r),
        2 => this.Reg(r) & 0xFFFF,
        _ => r < 4 ? this.Reg(r) & 0xFF : (this.Reg(r - 4) >> 8) & 0xFF,
    };

    /// <summary>Writes a register with 1, 2 or 4 bytes and leaves its other bits unchanged (byte registers as in <see cref="GetReg"/>).</summary>
    /// <param name="r">Index of the register.</param>
    /// <param name="size">Operand size in bytes (1, 2 or 4).</param>
    /// <param name="v">Value to write.</param>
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

    // ------------------------------------------------------------------ Flags & ALU

    /// <summary>Formats the registers and flags as one line for error messages.</summary>
    /// <returns>The registers and flags.</returns>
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
    /// <param name="limit">Address at which to stop (the start of the API thunks).</param>
    /// <param name="count">Maximum number of instructions.</param>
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

    /// <summary>Reads a byte for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>The value, zero-extended to 32 bits.</returns>
    internal uint JitRead8(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read8(a);
    }

    /// <summary>Reads a 16-bit value for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>The value, zero-extended to 32 bits.</returns>
    internal uint JitRead16(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read16(a);
    }

    /// <summary>Reads a 32-bit value for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>The value.</returns>
    internal uint JitRead32(uint a, uint at)
    {
        this.InstrStart = this.Eip = at;
        return this.Mem.Read32(a);
    }

    /// <summary>Writes a byte for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>True if the write hit compiled code, so the block must be left.</returns>
    internal bool JitWrite8(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write8(a, (byte)v);
        return this.SmcHit;
    }

    /// <summary>Writes a 16-bit value for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>True if the write hit compiled code, so the block must be left.</returns>
    internal bool JitWrite16(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write16(a, (ushort)v);
        return this.SmcHit;
    }

    /// <summary>Writes a 32-bit value for the instruction at <paramref name="at"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>True if the write hit compiled code, so the block must be left.</returns>
    internal bool JitWrite32(uint a, uint v, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write32(a, v);
        return this.SmcHit;
    }

    /// <summary>Executes a shift or rotate instruction including its flags.</summary>
    /// <param name="op">The operation as encoded in the reg field of the ModRM byte (0 = ROL … 7 = SAR).</param>
    /// <param name="v">Value to shift.</param>
    /// <param name="count">Number of bits.</param>
    /// <param name="size">Operand size in bytes (1, 2 or 4).</param>
    /// <returns>The result.</returns>
    internal uint JitShift(int op, uint v, int count, int size) => this.Shift(op, v, count, size);

    /// <summary>Multiplies two signed 32-bit values (IMUL) including the flags.</summary>
    /// <param name="a">First factor.</param>
    /// <param name="b">Second factor.</param>
    /// <returns>The low 32 bits of the product.</returns>
    internal uint JitIMul(uint a, uint b) => this.IMul2((int)a, (int)b, 4);

    /// <summary>Executes INC including its flags.</summary>
    /// <param name="v">The value.</param>
    /// <param name="size">Operand size in bytes (1, 2 or 4).</param>
    /// <returns>The result.</returns>
    internal uint JitInc(uint v, int size) => this.Inc(v, size);

    /// <summary>Executes DEC including its flags.</summary>
    /// <param name="v">The value.</param>
    /// <param name="size">Operand size in bytes (1, 2 or 4).</param>
    /// <returns>The result.</returns>
    internal uint JitDec(uint v, int size) => this.Dec(v, size);

    /// <summary>Evaluates a condition code (the low four bits of Jcc, SETcc and CMOVcc).</summary>
    /// <param name="cc">The condition code (0..15).</param>
    /// <returns>True if the condition is met.</returns>
    internal bool JitCond(int cc) => this.Cond(cc);

    /// <summary>Copies one XMM register to another.</summary>
    /// <param name="dst">Index of the target register.</param>
    /// <param name="src">Index of the source register.</param>
    internal void JitXmmMove(int dst, int src) => this.Xmm(src).CopyTo(this.Xmm(dst));

    /// <summary>Loads an XMM register from memory.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="reg">Index of the XMM register.</param>
    /// <param name="at">Address of the instruction.</param>
    internal void JitXmmLoad(uint a, int reg, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.Mem.Read(a, this.Xmm(reg));
    }

    /// <summary>Stores an XMM register in memory.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="reg">Index of the XMM register.</param>
    /// <param name="at">Address of the instruction.</param>
    /// <returns>True if the write hit compiled code, so the block must be left.</returns>
    internal bool JitXmmStore(uint a, int reg, uint at)
    {
        this.InstrStart = this.Eip = at;
        this.SmcHit = false;
        this.Mem.Write(a, this.Xmm(reg));
        return this.SmcHit;
    }

    /// <summary>Reads the carry flag.</summary>
    /// <returns>The flag as 0 or 1.</returns>
    internal uint JitCarry() => this.CF ? 1u : 0u;

    /// <summary>Executes the instruction at <paramref name="at"/> with the interpreter.</summary>
    /// <param name="at">Address of the instruction.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // called from compiled code: no slow warm-up phase
    internal void JitStep(uint at)
    {
        this.Eip = at;
        this.Step();
    }

    // ------------------------------------------------------------------ private helpers

    /// <summary>Register access without a bounds check (r is always 0..7).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref uint Reg(int r) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(this.R), r);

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

    private static bool[] BuildParity()
    {
        var p = new bool[256];
        for (int i = 0; i < 256; i++)
        {
            p[i] = (System.Numerics.BitOperations.PopCount((uint)i) & 1) == 0;
        }

        return p;
    }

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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Mask(int s) => s == 4 ? 0xFFFFFFFFu : s == 2 ? 0xFFFFu : 0xFFu;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Sign(int s) => s == 4 ? 0x80000000u : s == 2 ? 0x8000u : 0x80u;

    private static int SignExtend(uint v, int s) => s == 4 ? (int)v : s == 2 ? (short)v : (sbyte)v;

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
}
