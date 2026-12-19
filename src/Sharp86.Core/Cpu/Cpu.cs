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
        Mem = mem;
        _mem = mem.Base;
        mem.Unmapped += (_, _) => DropCodePage();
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
    ref uint Reg(int r) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(R), r);
    public uint Eip;
    public bool DF;
    public bool TF;
    public bool IF = true;
    public bool AC;
    public bool ID;

    // ---- Lazy arithmetic flags ----
    // CF, PF, AF, ZF, SF and OF are computed only when they are read. An ALU operation records its operands and
    // result; bits in _lazy say which flags still come from that record, the others are stored in _fv.
    const uint FC = 0x1;
    const uint FP = 0x4;
    const uint FA = 0x10;
    const uint FZ = 0x40;
    const uint FS = 0x80;
    const uint FO = 0x800;
    const uint AllArith = FC | FP | FA | FZ | FS | FO;
    const int LAdd = 0;
    const int LSub = 1;
    const int LLogic = 2;
    uint _fv;
    uint _lazy;
    int _lop;
    uint _la;
    uint _lb;
    uint _lc;
    uint _lr;
    uint _lmask;
    uint _lsign;

    public bool CF
    {
        get
        {
            return (_lazy & FC) != 0 ? LazyCF() : (_fv & FC) != 0;
        }

        set
        {
            _lazy &= ~FC;
            _fv = (_fv & ~FC) | (value ? FC : 0);
        }
    }
    public bool PF
    {
        get
        {
            return (_lazy & FP) != 0 ? Parity[_lr & 0xFF] : (_fv & FP) != 0;
        }

        set
        {
            _lazy &= ~FP;
            _fv = (_fv & ~FP) | (value ? FP : 0);
        }
    }
    public bool AF
    {
        get
        {
            return (_lazy & FA) != 0 ? LazyAF() : (_fv & FA) != 0;
        }

        set
        {
            _lazy &= ~FA;
            _fv = (_fv & ~FA) | (value ? FA : 0);
        }
    }
    public bool ZF
    {
        get
        {
            return (_lazy & FZ) != 0 ? _lr == 0 : (_fv & FZ) != 0;
        }

        set
        {
            _lazy &= ~FZ;
            _fv = (_fv & ~FZ) | (value ? FZ : 0);
        }
    }
    public bool SF
    {
        get
        {
            return (_lazy & FS) != 0 ? (_lr & _lsign) != 0 : (_fv & FS) != 0;
        }

        set
        {
            _lazy &= ~FS;
            _fv = (_fv & ~FS) | (value ? FS : 0);
        }
    }
    public bool OF
    {
        get
        {
            return (_lazy & FO) != 0 ? LazyOF() : (_fv & FO) != 0;
        }

        set
        {
            _lazy &= ~FO;
            _fv = (_fv & ~FO) | (value ? FO : 0);
        }
    }

    bool LazyCF() => _lop switch
    {
        LAdd => (ulong)_la + _lb + _lc > _lmask,
        LSub => (ulong)_la < (ulong)_lb + _lc,
        _ => false,
    };
    bool LazyOF() => _lop switch
    {
        LAdd => ((_la ^ _lr) & (_lb ^ _lr) & _lsign) != 0,
        LSub => ((_la ^ _lb) & (_la ^ _lr) & _lsign) != 0,
        _ => false,
    };
    bool LazyAF() => _lop != LLogic && ((_la ^ _lb ^ _lr) & 0x10) != 0;

    /// <summary>Stores the lazily computed value of the given flags, so the record can be reused.</summary>
    void Materialize(uint flags)
    {
        flags &= _lazy;
        if (flags == 0)
        {
            return;
        }

        uint v = 0;
        if ((flags & FC) != 0 && LazyCF())
        {
            v |= FC;
        }

        if ((flags & FA) != 0 && LazyAF())
        {
            v |= FA;
        }

        if ((flags & FO) != 0 && LazyOF())
        {
            v |= FO;
        }

        if ((flags & FP) != 0 && Parity[_lr & 0xFF])
        {
            v |= FP;
        }

        if ((flags & FZ) != 0 && _lr == 0)
        {
            v |= FZ;
        }

        if ((flags & FS) != 0 && (_lr & _lsign) != 0)
        {
            v |= FS;
        }

        _fv = (_fv & ~flags) | v;
        _lazy &= ~flags;
    }
    public uint FsBase;
    public uint GsBase;
    public readonly Memory Mem;
    readonly unsafe byte* _mem; // Mem.Base: host address of guest address 0
    public ulong InstructionCount;
    /// <summary>Dynamic recompiler (null = interpret everything).</summary>
    public Jit.BlockJit? Jit;
    public uint InstrStart { get; internal set; }

    // Decoding state of the current instruction
    uint _seg;          // segment base from prefix (only FS/GS != 0)
    bool _opSize;       // 0x66
    int _rep;           // 0, 0xF2, 0xF3
    int _reg;
    int _rm;
    uint _ea;
    bool _eIsReg;

    static readonly bool[] Parity = BuildParity();
    static bool[] BuildParity()
    {
        var p = new bool[256];
        for (int i = 0; i < 256; i++)
        {
            p[i] = (System.Numerics.BitOperations.PopCount((uint)i) & 1) == 0;
        }

        return p;
    }

    /// <summary>1 for the instruction prefix bytes.</summary>
    static ReadOnlySpan<byte> IsPrefix =>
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

    static readonly Stopwatch Clock = Stopwatch.StartNew();

    public uint Eflags
    {
        get
        {
            uint f = 2;
            if (CF)
            {
                f |= 1;
            }

            if (PF)
            {
                f |= 4;
            }

            if (AF)
            {
                f |= 0x10;
            }

            if (ZF)
            {
                f |= 0x40;
            }

            if (SF)
            {
                f |= 0x80;
            }

            if (TF)
            {
                f |= 0x100;
            }

            if (IF)
            {
                f |= 0x200;
            }

            if (DF)
            {
                f |= 0x400;
            }

            if (OF)
            {
                f |= 0x800;
            }

            if (AC)
            {
                f |= 0x40000;
            }

            if (ID)
            {
                f |= 0x200000;
            }

            return f;
        }
        set
        {
            CF = (value & 1) != 0;
            PF = (value & 4) != 0;
            AF = (value & 0x10) != 0;
            ZF = (value & 0x40) != 0;
            SF = (value & 0x80) != 0;
            TF = (value & 0x100) != 0;
            DF = (value & 0x400) != 0;
            OF = (value & 0x800) != 0;
            AC = (value & 0x40000) != 0;
            ID = (value & 0x200000) != 0;
        }
    }

    // ------------------------------------------------------------------ Helpers

    // Page of the code being executed: while EIP stays inside it, instructions are read directly from host memory.
    uint _codePageBase = 1; // never equal to a page base = invalid

    void DropCodePage() => _codePageBase = 1;

    unsafe void LoadCodePage(uint eip)
    {
        if (!Mem.IsMapped(eip))
        {
            Mem.Read8(eip); // raises MemoryFault
        }

        _codePageBase = eip & ~0xFFFu;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    unsafe byte Fetch8()
    {
        uint eip = Eip;
        if ((eip & ~0xFFFu) != _codePageBase)
        {
            LoadCodePage(eip);
        }

        Eip = eip + 1;
        return _mem[eip];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    unsafe ushort Fetch16()
    {
        uint eip = Eip;
        if ((eip & 0xFFF) <= 0xFFE && (eip & ~0xFFFu) == _codePageBase)
        {
            Eip = eip + 2;
            return *(ushort*)(_mem + eip);
        }
        var v = Mem.Read16(eip);
        Eip = eip + 2;
        return v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    unsafe uint Fetch32()
    {
        uint eip = Eip;
        if ((eip & 0xFFF) <= 0xFFC && (eip & ~0xFFFu) == _codePageBase)
        {
            Eip = eip + 4;
            return *(uint*)(_mem + eip);
        }
        var v = Mem.Read32(eip);
        Eip = eip + 4;
        return v;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint FetchImm(int size) => size == 1 ? Fetch8() : size == 2 ? Fetch16() : Fetch32();
    int OS => _opSize ? 2 : 4;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Mask(int s) => s == 4 ? 0xFFFFFFFFu : s == 2 ? 0xFFFFu : 0xFFu;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Sign(int s) => s == 4 ? 0x80000000u : s == 2 ? 0x8000u : 0x80u;
    static int SignExtend(uint v, int s) => s == 4 ? (int)v : s == 2 ? (short)v : (sbyte)v;

    public void Push32(uint v)
    {
        R[ESP] -= 4;
        Mem.Write32(R[ESP], v);
    }
    public uint Pop32()
    {
        uint v = Mem.Read32(R[ESP]);
        R[ESP] += 4;
        return v;
    }
    void Push16(ushort v)
    {
        R[ESP] -= 2;
        Mem.Write16(R[ESP], v);
    }
    ushort Pop16()
    {
        ushort v = Mem.Read16(R[ESP]);
        R[ESP] += 2;
        return v;
    }
    void PushOS(uint v)
    {
        if (_opSize)
        {
            Push16((ushort)v);
        }
        else
        {
            Push32(v);
        }
    }
    uint PopOS() => _opSize ? Pop16() : Pop32();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetReg(int r, int size) => size switch
    {
        4 => Reg(r),
        2 => Reg(r) & 0xFFFF,
        _ => r < 4 ? Reg(r) & 0xFF : (Reg(r - 4) >> 8) & 0xFF,
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetReg(int r, int size, uint v)
    {
        switch (size)
        {
            case 4: Reg(r) = v; break;
            case 2: Reg(r) = (Reg(r) & 0xFFFF0000) | (v & 0xFFFF); break;
            default:
                if (r < 4)
                {
                    Reg(r) = (Reg(r) & 0xFFFFFF00) | (v & 0xFF);
                }
                else
                {
                    Reg(r - 4) = (Reg(r - 4) & 0xFFFF00FF) | ((v & 0xFF) << 8);
                }

                break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint ReadMem(uint a, int size) => size == 4 ? Mem.Read32(a) : size == 2 ? Mem.Read16(a) : Mem.Read8(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void WriteMem(uint a, int size, uint v)
    {
        if (size == 4)
        {
            Mem.Write32(a, v);
        }
        else if (size == 2)
        {
            Mem.Write16(a, (ushort)v);
        }
        else
        {
            Mem.Write8(a, (byte)v);
        }
    }

    void DecodeModRM() => DecodeModRMInline();

    /// <summary>Decodes ModRM/SIB/displacement into _reg, _rm, _eIsReg and _ea (inlined into the fast paths).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void DecodeModRMInline()
    {
        int b = Fetch8();
        int mod = b >> 6, rm = b & 7;
        _reg = (b >> 3) & 7;
        _rm = rm;
        if (mod == 3)
        {
            _eIsReg = true;
            return;
        }
        _eIsReg = false;
        uint a;
        if (rm == 4)
        {
            int sib = Fetch8();
            int idx = (sib >> 3) & 7, bas = sib & 7;
            a = idx == 4 ? 0 : Reg(idx) << (sib >> 6);
            if (bas == 5 && mod == 0)
            {
                a += Fetch32();
            }
            else
            {
                a += Reg(bas);
            }
        }
        else if (rm == 5 && mod == 0)
        {
            _ea = Fetch32() + _seg;
            return;
        }
        else
        {
            a = Reg(rm);
        }

        if (mod == 1)
        {
            a += (uint)(sbyte)Fetch8();
        }
        else if (mod == 2)
        {
            a += Fetch32();
        }

        _ea = a + _seg;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint ReadE(int size) => _eIsReg ? GetReg(_rm, size) : ReadMem(_ea, size);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void WriteE(int size, uint v)
    {
        if (_eIsReg)
        {
            SetReg(_rm, size, v);
        }
        else
        {
            WriteMem(_ea, size, v);
        }
    }
    void RequireMem()
    {
        if (_eIsReg)
        {
            throw Illegal();
        }
    }

    GuestException Illegal(string? what = null)
    {
        Eip = InstrStart;
        var bytes = new List<string>();
        try
        {
            for (int i = 0; i < 8; i++)
            {
                bytes.Add(Mem.Read8(InstrStart + (uint)i).ToString("X2"));
            }
        }
        catch (MemoryFault) { }
        return new GuestException(GuestException.IllegalInstruction,
            $"Unsupported/invalid instruction at 0x{InstrStart:X8}: {string.Join(' ', bytes)}{(what != null ? " (" + what + ")" : "")}");
    }

    // ------------------------------------------------------------------ Flags & ALU

    /// <summary>Sets ZF, SF and PF from a result (the other flags keep their values).</summary>
    void SetSZP(uint res, int size)
    {
        Materialize(FC | FA | FO);
        _lr = res & Mask(size);
        _lsign = Sign(size);
        _lazy |= FZ | FS | FP;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint Add(uint a, uint b, uint c, int size)
    {
        uint m = Mask(size);
        a &= m;
        b &= m;
        uint res = (a + b + c) & m;
        _lop = LAdd;
        _la = a;
        _lb = b;
        _lc = c;
        _lr = res;
        _lmask = m;
        _lsign = Sign(size);
        _lazy = AllArith;
        return res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint Sub(uint a, uint b, uint c, int size)
    {
        uint m = Mask(size);
        a &= m;
        b &= m;
        uint res = (a - b - c) & m;
        _lop = LSub;
        _la = a;
        _lb = b;
        _lc = c;
        _lr = res;
        _lmask = m;
        _lsign = Sign(size);
        _lazy = AllArith;
        return res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint Logic(uint res, int size)
    {
        uint m = Mask(size);
        res &= m;
        _lop = LLogic;
        _lr = res;
        _lmask = m;
        _lsign = Sign(size);
        _lazy = AllArith;
        return res;
    }

    uint Alu(int op, uint a, uint b, int size) => op switch
    {
        0 => Add(a, b, 0, size),
        1 => Logic(a | b, size),
        2 => Add(a, b, CF ? 1u : 0u, size),
        3 => Sub(a, b, CF ? 1u : 0u, size),
        4 => Logic(a & b, size),
        5 => Sub(a, b, 0, size),
        6 => Logic(a ^ b, size),
        _ => Sub(a, b, 0, size), // CMP
    };

    uint Inc(uint v, int size)
    {
        bool c = CF;
        var r = Add(v, 1, 0, size);
        CF = c;
        return r;
    }
    uint Dec(uint v, int size)
    {
        bool c = CF;
        var r = Sub(v, 1, 0, size);
        CF = c;
        return r;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool Cond(int cc)
    {
        bool r = (cc >> 1) switch
        {
            0 => OF,
            1 => CF,
            2 => ZF,
            3 => CF || ZF,
            4 => SF,
            5 => PF,
            6 => SF != OF,
            _ => ZF || SF != OF,
        };
        return (cc & 1) != 0 ? !r : r;
    }

    uint Shift(int op, uint v, int count, int size)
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
                    CF = (r & 1) != 0;
                    OF = ((r & sb) != 0) ^ CF;
                    return r;
                }
            case 1: // ROR
                {
                    int c = count % bits;
                    r = c == 0 ? v : ((v >> c) | (v << (bits - c))) & m;
                    CF = (r & sb) != 0;
                    OF = ((r & sb) != 0) ^ ((r & (sb >> 1)) != 0);
                    return r;
                }
            case 2: // RCL
                {
                    int c = count % (bits + 1);
                    r = v;
                    bool cf = CF;
                    for (int i = 0; i < c; i++)
                    {
                        bool n = (r & sb) != 0;
                        r = ((r << 1) | (cf ? 1u : 0u)) & m;
                        cf = n;
                    }
                    CF = cf;
                    OF = ((r & sb) != 0) ^ CF;
                    return r;
                }
            case 3: // RCR
                {
                    int c = count % (bits + 1);
                    r = v;
                    bool cf = CF;
                    OF = ((r & sb) != 0) ^ cf;
                    for (int i = 0; i < c; i++)
                    {
                        bool n = (r & 1) != 0;
                        r = (r >> 1) | (cf ? sb : 0);
                        cf = n;
                    }
                    CF = cf;
                    return r;
                }
            case 4:
            case 6: // SHL/SAL
                r = count < bits ? (v << count) & m : 0;
                CF = count <= bits && ((v >> (bits - count)) & 1) != 0;
                OF = ((r & sb) != 0) ^ CF;
                AF = false;
                SetSZP(r, size);
                return r;
            case 5: // SHR
                r = count < bits ? v >> count : 0;
                CF = count <= bits && ((v >> (count - 1)) & 1) != 0;
                OF = (v & sb) != 0;
                AF = false;
                SetSZP(r, size);
                return r;
            default: // SAR
                {
                    int sv = SignExtend(v, size);
                    r = (uint)(sv >> Math.Min(count, 31)) & m;
                    CF = ((sv >> Math.Min(count - 1, 31)) & 1) != 0;
                    OF = false;
                    AF = false;
                    SetSZP(r, size);
                    return r;
                }
        }
    }

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 8; i++)
        {
            sb.Append($"{RegNames[i]}={R[i]:X8} ");
        }

        sb.Append($"EIP={Eip:X8} EFL={Eflags:X8}");
        return sb.ToString();
    }

    /// <summary>Executes exactly one instruction.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Step()
    {
        InstrStart = Eip;
        _seg = 0;
        _opSize = false;
        _rep = 0;
        byte op;
        while (true)
        {
            op = Fetch8();
            if (IsPrefix[op] == 0)
            {
                break;
            }

            switch (op)
            {
                case 0x66: _opSize = true; continue;
                case 0xF2: case 0xF3: _rep = op; continue;
                case 0xF0: continue; // LOCK – irrelevant when single-threaded
                case 0x64: _seg = FsBase; continue;
                case 0x65: _seg = GsBase; continue;
                case 0x26: case 0x2E: case 0x36: case 0x3E: continue;
                case 0x67: throw Illegal("16-bit addressing");
            }
            break;
        }
        if (_opSize || _rep != 0 || !ExecuteFast(op))
        {
            Execute(op);
        }
    }

    /// <summary>Runs at most <paramref name="count"/> instructions while EIP stays below <paramref name="limit"/>.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)] // keeps the hot loop out of the caller's (OSR) code
    public void Run(uint limit, int count)
    {
        if (Jit != null)
        {
            Jit.Run(limit, count);
            return;
        }
        int n = 0;
        try
        {
            while (n < count && Eip < limit)
            {
                Step();
                n++;
            }
        }
        finally
        {
            InstructionCount += (ulong)n;
        }
    }

    // ---- Helpers called by compiled blocks (Jit/BlockCompiler.cs) on their slow paths ----

    internal bool SmcHit; // set when a write hit a page with compiled code

    internal uint JitRead8(uint a, uint at)
    {
        InstrStart = Eip = at;
        return Mem.Read8(a);
    }
    internal uint JitRead16(uint a, uint at)
    {
        InstrStart = Eip = at;
        return Mem.Read16(a);
    }
    internal uint JitRead32(uint a, uint at)
    {
        InstrStart = Eip = at;
        return Mem.Read32(a);
    }
    internal bool JitWrite8(uint a, uint v, uint at)
    {
        InstrStart = Eip = at;
        SmcHit = false;
        Mem.Write8(a, (byte)v);
        return SmcHit;
    }
    internal bool JitWrite16(uint a, uint v, uint at)
    {
        InstrStart = Eip = at;
        SmcHit = false;
        Mem.Write16(a, (ushort)v);
        return SmcHit;
    }
    internal bool JitWrite32(uint a, uint v, uint at)
    {
        InstrStart = Eip = at;
        SmcHit = false;
        Mem.Write32(a, v);
        return SmcHit;
    }
    internal uint JitShift(int op, uint v, int count, int size) => Shift(op, v, count, size);
    internal uint JitIMul(uint a, uint b) => IMul2((int)a, (int)b, 4);
    internal uint JitInc(uint v, int size) => Inc(v, size);
    internal uint JitDec(uint v, int size) => Dec(v, size);
    internal bool JitCond(int cc) => Cond(cc);
    internal void JitXmmMove(int dst, int src) => Xmm(src).CopyTo(Xmm(dst));
    internal void JitXmmLoad(uint a, int reg, uint at)
    {
        InstrStart = Eip = at;
        Mem.Read(a, Xmm(reg));
    }
    internal bool JitXmmStore(uint a, int reg, uint at)
    {
        InstrStart = Eip = at;
        SmcHit = false;
        Mem.Write(a, Xmm(reg));
        return SmcHit;
    }
    internal uint JitCarry() => CF ? 1u : 0u;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // called from compiled code: no slow warm-up phase
    internal void JitStep(uint at)
    {
        Eip = at;
        Step();
    }
}
