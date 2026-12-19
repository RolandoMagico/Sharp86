using System.Reflection;
using System.Reflection.Emit;
using Sharp86.Core;

namespace Sharp86.Cpu.Jit;

/// <summary>A compiled block: runs from its start address and returns the number of x86 instructions executed.</summary>
delegate int BlockFn(X86Cpu cpu);

/// <summary>
/// Translates a run of x86 instructions into one .NET method (IL via <see cref="DynamicMethod"/>); the .NET JIT then
/// turns it into native code. The eight registers live in IL locals while the block runs and go back to
/// <see cref="X86Cpu.R"/> at every exit. Memory accesses check the page table inline and read host memory directly;
/// only the slow path (unmapped page, page boundary, page with compiled code) calls into the CPU, which then raises
/// faults with the registers stored. Instructions without a translation are executed by the interpreter from inside
/// the block. Flags use the interpreter's lazy record, written only when a later instruction can read it.
/// </summary>
sealed unsafe class BlockCompiler
{
    public const int MaxInsns = 128;
    const int LoopBudget = 20000; // instructions a block may loop before it returns to the dispatcher

    static readonly Type T = typeof(X86Cpu);
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    static FieldInfo F(string n) => T.GetField(n, All) ?? throw new MissingFieldException(n);
    static MethodInfo M(string n) => T.GetMethod(n, All) ?? throw new MissingMethodException(n);
    static int C(string n) => Convert.ToInt32(F(n).GetRawConstantValue());

    static readonly FieldInfo FR = F("R");
    static readonly FieldInfo FEip = F("Eip");
    static readonly FieldInfo FFs = F("FsBase");
    static readonly FieldInfo FGs = F("GsBase");
    static readonly FieldInfo FLop = F("_lop");
    static readonly FieldInfo FLa = F("_la");
    static readonly FieldInfo FLb = F("_lb");
    static readonly FieldInfo FLc = F("_lc");
    static readonly FieldInfo FLr = F("_lr");
    static readonly FieldInfo FLmask = F("_lmask");
    static readonly FieldInfo FLsign = F("_lsign");
    static readonly FieldInfo FLazy = F("_lazy");
    static readonly FieldInfo FFv = F("_fv");
    static readonly MethodInfo MRead8 = M("JitRead8");
    static readonly MethodInfo MRead16 = M("JitRead16");
    static readonly MethodInfo MRead32 = M("JitRead32");
    static readonly MethodInfo MWrite8 = M("JitWrite8");
    static readonly MethodInfo MWrite16 = M("JitWrite16");
    static readonly MethodInfo MWrite32 = M("JitWrite32");
    static readonly MethodInfo MShift = M("JitShift");
    static readonly MethodInfo MIMul = M("JitIMul");
    static readonly MethodInfo MInc = M("JitInc");
    static readonly MethodInfo MDec = M("JitDec");
    static readonly MethodInfo MCond = M("JitCond");
    static readonly MethodInfo MCarry = M("JitCarry");
    static readonly MethodInfo MStep = M("JitStep");
    static readonly MethodInfo MXmmMove = M("JitXmmMove");
    static readonly MethodInfo MXmmLoad = M("JitXmmLoad");
    static readonly MethodInfo MXmmStore = M("JitXmmStore");
    static readonly FieldInfo FXmm = F("_xmm");
    static readonly int LAdd = C("LAdd");
    static readonly int LSub = C("LSub");
    static readonly int LLogic = C("LLogic");
    // Producer kinds of the recompiler only (mapped to the CPU's record by Record):
    // INC/DEC (CF kept from before, in _pc as 0/1) and "SZP" producers (shifts, IMUL): ZF/SF/PF from the result,
    // CF/OF already computed in _pc (as EFLAGS bits), AF cleared.
    const int KInc = 10;
    const int KDec = 11;
    const int KSzp = 12;
    const uint FlagCF = 0x1;
    const uint FlagOF = 0x800;
    const uint FlagsSZP = 0x4 | 0x40 | 0x80;
    static readonly uint AllArith = (uint)Convert.ToInt64(F("AllArith").GetRawConstantValue());

    readonly Memory _mem;
    ILGenerator _il = null!;
    List<Insn> _insns = null!;
    Dictionary<uint, int> _index = null!;
    Label[] _labels = null!;
    bool[] _liveAfter = null!;
    bool[] _fastCond = null!;
    bool[] _fastCarry = null!;
    (int kind, int size, bool carry)? _pending; // producer whose lazy record was skipped (recorded on early exits)
    readonly LocalBuilder[] _r = new LocalBuilder[8];
    LocalBuilder _regs = null!;
    LocalBuilder _executed = null!;
    LocalBuilder _addr = null!;
    LocalBuilder _wv = null!;
    LocalBuilder _rv = null!;
    LocalBuilder _t0 = null!;
    LocalBuilder _t1 = null!;
    LocalBuilder _pa = null!;
    LocalBuilder _pb = null!;
    LocalBuilder _pc = null!;
    LocalBuilder _pres = null!;
    LocalBuilder _smc = null!;
    LocalBuilder _l = null!;
    // last flag producer whose operands are in _pa/_pb/_pres (-1 = unknown)
    int _prodKind = -1;
    int _prodSize;
    bool _wrote;                   // the current instruction wrote memory
    int _cur;                      // index of the instruction being emitted

    public BlockCompiler(Memory mem) => this._mem = mem;

    /// <summary>The instructions of the last compiled block.</summary>
    public IReadOnlyList<Insn> Insns => this._insns;

    // ------------------------------------------------------------------ Planning

    /// <summary>Decodes the block at <paramref name="start"/>; null if nothing worth compiling.</summary>
    List<Insn>? Plan(uint start, Func<uint, bool> allowed)
    {
        var list = new List<Insn>();
        uint p = start;
        while (list.Count < MaxInsns && allowed(p))
        {
            var d = Decoder.Decode(this._mem, p);
            if (d == null)
            {
                break;
            }

            (d.Kind, d.Flags) = Classify(d);
            list.Add(d);
            p = d.Next;
            if (d.Kind is InsnKind.NativeEnd or InsnKind.FallbackEnd)
            {
                break;
            }
        }
        // Code that is mostly interpreted anyway (x87, SSE) runs faster in the plain interpreter
        int native = list.Count(d => d.Kind is InsnKind.Native or InsnKind.NativeEnd);
        return native == 0 || native * 3 < list.Count * 2 ? null : list;
    }

    static (InsnKind, FlagUse) Classify(Insn d)
    {
        var fb = (d.ControlFlow ? InsnKind.FallbackEnd : InsnKind.Fallback, FlagUse.ReadWrite);
        if (IsXmmMove(d))
        {
            return (InsnKind.Native, FlagUse.None);
        }

        if (d.OpSize || d.Rep != 0)
        {
            return fb;
        }

        var nat = (InsnKind.Native, FlagUse.None);
        byte op = d.Op;
        if (op < 0x40 && op != 0x0F)
        {
            if ((op & 7) > 5)
            {
                return fb;
            }

            int alu = op >> 3;
            return (InsnKind.Native, alu is 2 or 3 ? FlagUse.ReadWrite : FlagUse.Write);
        }
        switch (op)
        {
            case >= 0x40 and <= 0x4F: return (InsnKind.Native, FlagUse.ReadWrite);
            case >= 0x50 and <= 0x5F: case 0x68: case 0x6A: return nat;
            case 0x69: case 0x6B: return (InsnKind.Native, FlagUse.Write);
            case >= 0x70 and <= 0x7F: return (InsnKind.Native, FlagUse.Read);
            case 0x80: case 0x81: case 0x83: return (InsnKind.Native, d.Reg is 2 or 3 ? FlagUse.ReadWrite : FlagUse.Write);
            case 0x84: case 0x85: case 0xA8: case 0xA9: return (InsnKind.Native, FlagUse.Write);
            case 0x87: return d.IsRegOperand ? nat : fb;
            case >= 0x88 and <= 0x8B: return nat;
            case 0x8D: return d.IsRegOperand ? fb : nat;
            case 0x8F: return d.Reg == 0 ? nat : fb;
            case >= 0x90 and <= 0x99: return nat;
            case >= 0xA0 and <= 0xA3: return nat;
            case >= 0xB0 and <= 0xBF: return nat;
            case 0xC0:
            case 0xC1:
            case 0xD0:
            case 0xD1:
            case 0xD2:
            case 0xD3:
                return (InsnKind.Native, ShiftCount(d) > 0 ? FlagUse.Write : FlagUse.ReadWrite);
            case 0xC2: case 0xC3: case 0xE8: case 0xE9: case 0xEB: return (InsnKind.NativeEnd, FlagUse.None);
            case 0xC6: case 0xC7: return d.Reg == 0 ? nat : fb;
            case 0xC9: return nat;
            case 0xF6:
            case 0xF7:
                return d.Reg switch
                {
                    0 or 1 or 3 => (InsnKind.Native, FlagUse.Write),
                    2 => nat,
                    _ => fb,
                };
            case 0xFE: return d.Reg <= 1 ? (InsnKind.Native, FlagUse.ReadWrite) : fb;
            case 0xFF:
                return d.Reg switch
                {
                    0 or 1 => (InsnKind.Native, FlagUse.ReadWrite),
                    2 or 4 => (InsnKind.NativeEnd, FlagUse.None),
                    6 => nat,
                    _ => fb,
                };
            case 0x0F:
                return d.Op2 switch
                {
                    >= 0x80 and <= 0x8F => (InsnKind.Native, FlagUse.Read),
                    >= 0x90 and <= 0x9F => (InsnKind.Native, FlagUse.Read),
                    >= 0x40 and <= 0x4F => (InsnKind.Native, FlagUse.Read),
                    0xB6 or 0xB7 or 0xBE or 0xBF => nat,
                    0xAF => (InsnKind.Native, FlagUse.Write),
                    _ => fb,
                };
            default: return fb;
        }
    }

    /// <summary>
    /// 16-byte moves between XMM registers and memory: MOVDQA/MOVDQU (66/F3 0F 6F/7F), MOVAPS/MOVAPD (0F 28/29),
    /// MOVUPS/MOVUPD (0F 10/11). Used by memcpy/memset of the C runtimes.
    /// </summary>
    static bool IsXmmMove(Insn d)
    {
        if (d.Op != 0x0F)
        {
            return false;
        }

        return d.Op2 switch
        {
            0x6F or 0x7F => (d.OpSize && d.Rep == 0) || (!d.OpSize && d.Rep == 0xF3),
            0x28 or 0x29 or 0x10 or 0x11 => d.Rep == 0,
            _ => false,
        };
    }

    /// <summary>
    /// Constant count of SHL/SHR/SAR that is translated inline (1 .. operand bits - 1); 0 for rotates, counts in CL
    /// and other counts (those go to the CPU's helper).
    /// </summary>
    static int ShiftCount(Insn d)
    {
        if (d.Reg < 4 || d.Op is 0xD2 or 0xD3)
        {
            return 0;
        }

        int bits = (d.Op & 1) == 0 ? 8 : 32;
        int c = d.Op is 0xD0 or 0xD1 ? 1 : (int)(d.Imm & 0x1F);
        return c < bits ? c : 0;
    }

    /// <summary>INC/DEC, ADC/SBB: instructions that read CF from the previous producer.</summary>
    static bool ReadsCarry(Insn d)
    {
        byte op = d.Op;
        if (op is >= 0x40 and <= 0x4F)
        {
            return true;
        }

        if (op is 0xFE or 0xFF)
        {
            return d.Reg <= 1;
        }

        if (op < 0x40 && op != 0x0F)
        {
            return (op >> 3) is 2 or 3;
        }

        if (op is 0x80 or 0x81 or 0x83)
        {
            return d.Reg is 2 or 3;
        }

        return false;
    }

    /// <summary>Can CF be computed from the locals of a producer of kind pk?</summary>
    static bool CarryKnown(int pk) => pk == LAdd || pk == LSub || pk == LLogic || pk is KInc or KDec or KSzp;

    static uint BranchTarget(Insn d) => d.Op switch
    {
        >= 0x70 and <= 0x7F or 0xEB => (uint)(d.Next + (sbyte)d.Imm),
        _ => d.Next + d.Imm, // E8, E9, 0F 8x
    };

    // ------------------------------------------------------------------ Compilation

    public BlockFn? Compile(uint start, Func<uint, bool> allowed)
    {
        var list = this.Plan(start, allowed);
        if (list == null)
        {
            return null;
        }

        this._insns = list;
        int n = list.Count;
        this._index = new Dictionary<uint, int>(n);
        for (int i = 0; i < n; i++)
        {
            this._index[list[i].Addr] = i;
        }

        // Instructions that are reached by a jump inside the block
        var targets = new HashSet<int>();
        foreach (var d in list)
        {
            if (d.Kind is InsnKind.Native or InsnKind.NativeEnd && IsRelBranch(d) && this._index.TryGetValue(BranchTarget(d), out int k))
            {
                targets.Add(k);
            }
        }

        // Conditions that can be evaluated from the operands of the last producer in IL locals (no flag record)
        this._fastCond = new bool[n];
        this._fastCarry = new bool[n];
        int pk = -1;
        for (int i = 0; i < n; i++)
        {
            var d = list[i];
            if (targets.Contains(i))
            {
                pk = -1;
            }

            if (d.Kind is InsnKind.Fallback or InsnKind.FallbackEnd)
            {
                pk = -1;
                continue;
            }
            int cc = CondCode(d);
            if (cc >= 0)
            {
                this._fastCond[i] = FastCond(pk, cc >> 1);
            }

            if (ReadsCarry(d))
            {
                this._fastCarry[i] = CarryKnown(pk);
            }

            pk = ProducerKind(d, pk);
        }

        // Flag liveness over the block's control flow (loops included): a producer writes the lazy record only if a
        // path from it reaches an instruction that reads the fields, or leaves the block, before the flags are
        // overwritten. A producer whose record is skipped stays "pending" and is recorded on early exits.
        this._liveAfter = new bool[n];
        var liveIn = new bool[n];
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int i = n - 1; i >= 0; i--)
            {
                var d = list[i];
                bool outLive = false;
                bool linear = d.Kind is InsnKind.Native or InsnKind.Fallback;
                if (linear && !(d.Op is 0xE9 or 0xEB))
                {
                    outLive |= i + 1 < n ? liveIn[i + 1] : true;
                }

                if (d.Kind is InsnKind.NativeEnd or InsnKind.FallbackEnd)
                {
                    outLive |= !(d.Op is 0xE9 or 0xEB) || !this._index.TryGetValue(BranchTarget(d), out int t) || liveIn[t];
                }

                if (d.Kind == InsnKind.Native && CondCode(d) >= 0 && IsRelBranch(d))
                {
                    outLive |= !this._index.TryGetValue(BranchTarget(d), out int t) || liveIn[t];
                }

                bool reads = (d.Flags & FlagUse.Read) != 0 && !this._fastCond[i] && !this._fastCarry[i];
                bool writes = (d.Flags & FlagUse.Write) != 0;
                bool inLive = reads || (!writes && outLive);
                if (outLive != this._liveAfter[i] || inLive != liveIn[i])
                {
                    changed = true;
                }

                this._liveAfter[i] = outLive;
                liveIn[i] = inLive;
            }
        }

        var dm = new DynamicMethod($"x86_{start:X8}", typeof(int), [T], T, skipVisibility: true);
        this._il = dm.GetILGenerator();
        var il = this._il;
        for (int r = 0; r < 8; r++)
        {
            this._r[r] = il.DeclareLocal(typeof(uint));
        }

        this._regs = il.DeclareLocal(typeof(uint[]));
        this._executed = il.DeclareLocal(typeof(int));
        this._addr = il.DeclareLocal(typeof(uint));
        this._wv = il.DeclareLocal(typeof(uint));
        this._rv = il.DeclareLocal(typeof(uint));
        this._t0 = il.DeclareLocal(typeof(uint));
        this._t1 = il.DeclareLocal(typeof(uint));
        this._pa = il.DeclareLocal(typeof(uint));
        this._pb = il.DeclareLocal(typeof(uint));
        this._pc = il.DeclareLocal(typeof(uint));
        this._pres = il.DeclareLocal(typeof(uint));
        this._smc = il.DeclareLocal(typeof(bool));
        this._l = il.DeclareLocal(typeof(long));
        this._labels = new Label[n];
        for (int i = 0; i < n; i++)
        {
            this._labels[i] = il.DefineLabel();
        }

        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, FR);
        il.Emit(OpCodes.Stloc, this._regs);
        this.Reload();
        this._prodKind = -1;
        this._pending = null;

        bool ended = false;
        for (int i = 0; i < n; i++)
        {
            var d = list[i];
            il.MarkLabel(this._labels[i]);
            if (targets.Contains(i))
            {
                this._prodKind = -1;
                this._pending = null;
            }
            this._cur = i;
            this._wrote = false;
            ended = false;
            switch (d.Kind)
            {
                case InsnKind.Fallback:
                    {
                        // Runs of interpreted instructions store and reload the registers only once
                        bool flush = i == 0 || list[i - 1].Kind != InsnKind.Fallback || targets.Contains(i);
                        bool reload = i + 1 >= n || list[i + 1].Kind is not (InsnKind.Fallback or InsnKind.FallbackEnd) || targets.Contains(i + 1);
                        this.EmitFallback(d, i, end: false, flush, reload);
                        break;
                    }
                case InsnKind.FallbackEnd:
                    this.EmitFallback(d, i, end: true, flush: i == 0 || list[i - 1].Kind != InsnKind.Fallback || targets.Contains(i), reload: false);
                    ended = true;
                    break;
                default:
                    ended = this.EmitNative(d, i);
                    if (this._wrote && !ended)
                    {
                        var go = il.DefineLabel();
                        il.Emit(OpCodes.Ldloc, this._smc);
                        il.Emit(OpCodes.Brfalse, go);
                        this.ExitConst(d.Next, i + 1); // the instruction changed compiled code: continue outside
                        il.MarkLabel(go);
                    }
                    break;
            }
        }
        if (!ended)
        {
            this.ExitConst(list[n - 1].Next, n);
        }

        return (BlockFn)dm.CreateDelegate(typeof(BlockFn));
    }

    /// <summary>Condition code (0..15) of Jcc/SETcc/CMOVcc, -1 for other instructions.</summary>
    static int CondCode(Insn d)
    {
        if (d.Kind is not (InsnKind.Native or InsnKind.NativeEnd))
        {
            return -1;
        }

        if (d.Op is >= 0x70 and <= 0x7F)
        {
            return d.Op - 0x70;
        }

        if (d.Op == 0x0F && d.Op2 is >= 0x80 and <= 0x8F)
        {
            return d.Op2 - 0x80;
        }

        if (d.Op == 0x0F && d.Op2 is >= 0x90 and <= 0x9F)
        {
            return d.Op2 - 0x90;
        }

        if (d.Op == 0x0F && d.Op2 is >= 0x40 and <= 0x4F)
        {
            return d.Op2 - 0x40;
        }

        return -1;
    }

    /// <summary>Can condition group c (cc >> 1) be computed from the operands of a producer of kind pk?</summary>
    static bool FastCond(int pk, int c) =>
        pk == LSub ? c is 1 or 2 or 3 or 4 or 6 or 7 :
        pk == LLogic ? c is 0 or 1 or 2 or 3 or 4 or 6 or 7 :
        pk == LAdd ? c is 1 or 2 or 4 :
        pk == KSzp ? c is 0 or 1 or 2 or 3 or 4 :
        pk is KInc or KDec && c is 1 or 2 or 4;

    /// <summary>Producer kind after a translated instruction (mirrors what EmitNative does with _prodKind).</summary>
    static int ProducerKind(Insn d, int pk)
    {
        byte op = d.Op;
        if (op is >= 0x40 and <= 0x4F)
        {
            return op < 0x48 ? KInc : KDec;
        }

        if (op is 0xFE or 0xFF && d.Reg <= 1)
        {
            return d.Reg == 0 ? KInc : KDec;
        }

        if ((d.Flags & FlagUse.Write) == 0)
        {
            return pk;
        }

        if ((d.Flags & FlagUse.Read) != 0)
        {
            return -1; // helpers and ADC/SBB: flags in the fields
        }

        if (op is 0x69 or 0x6B or 0xC0 or 0xC1 or 0xD0 or 0xD1 || op == 0x0F && d.Op2 == 0xAF)
        {
            return KSzp;
        }

        int alu = op < 0x40 && op != 0x0F ? op >> 3 : op is 0x80 or 0x81 or 0x83 ? d.Reg : -1;
        if (alu >= 0)
        {
            return alu switch { 0 => LAdd, 5 or 7 => LSub, _ => LLogic };
        }

        if (op is 0xF6 or 0xF7)
        {
            return d.Reg == 3 ? LSub : LLogic; // NEG / TEST
        }

        return LLogic; // TEST r/m, r / TEST A, imm
    }

    static bool IsRelBranch(Insn d) =>
        d.Op is (>= 0x70 and <= 0x7F) or 0xEB or 0xE9 || (d.Op == 0x0F && d.Op2 is >= 0x80 and <= 0x8F);

    // ------------------------------------------------------------------ Basic emitters

    void Ld(uint v) => this._il.Emit(OpCodes.Ldc_I4, (int)v);
    void Ld(int v) => this._il.Emit(OpCodes.Ldc_I4, v);
    void LdR(int r) => this._il.Emit(OpCodes.Ldloc, this._r[r]);
    void StR(int r) => this._il.Emit(OpCodes.Stloc, this._r[r]);

    /// <summary>Pushes the 8-bit register r (AL, CL, DL, BL, AH, CH, DH, BH).</summary>
    void LdR8(int r)
    {
        this.LdR(r & 3);
        if (r >= 4)
        {
            this.Ld(8);
            this._il.Emit(OpCodes.Shr_Un);
        }
        this.Ld(0xFF);
        this._il.Emit(OpCodes.And);
    }

    /// <summary>Pops a value into the 8-bit register r.</summary>
    void StR8(int r)
    {
        var il = this._il;
        il.Emit(OpCodes.Stloc, this._t1);
        int shift = r >= 4 ? 8 : 0;
        this.LdR(r & 3);
        this.Ld(~(0xFFu << shift));
        il.Emit(OpCodes.And);
        il.Emit(OpCodes.Ldloc, this._t1);
        this.Ld(0xFF);
        il.Emit(OpCodes.And);
        if (shift != 0)
        {
            this.Ld(8);
            il.Emit(OpCodes.Shl);
        }
        il.Emit(OpCodes.Or);
        this.StR(r & 3);
    }

    void LdReg(int r, int size)
    {
        if (size == 1)
        {
            this.LdR8(r);
        }
        else
        {
            this.LdR(r);
        }
    }

    void StReg(int r, int size)
    {
        if (size == 1)
        {
            this.StR8(r);
        }
        else
        {
            this.StR(r);
        }
    }

    void Flush()
    {
        for (int r = 0; r < 8; r++)
        {
            this._il.Emit(OpCodes.Ldloc, this._regs);
            this.Ld(r);
            this.LdR(r);
            this._il.Emit(OpCodes.Stelem_I4);
        }
    }

    void Reload()
    {
        for (int r = 0; r < 8; r++)
        {
            this._il.Emit(OpCodes.Ldloc, this._regs);
            this.Ld(r);
            this._il.Emit(OpCodes.Ldelem_U4);
            this.StR(r);
        }
    }

    /// <summary>
    /// Calls a CPU helper whose arguments are on the stack. The registers are stored before and reloaded after the
    /// call, so no register local is live across a call: the .NET JIT can then keep them in host registers (values
    /// live across calls would need callee-saved registers, of which there are too few, and get spilled everywhere).
    /// </summary>
    void CallHelper(MethodInfo m)
    {
        this.Flush();
        this._il.Emit(OpCodes.Call, m);
        this.Reload();
    }

    void Return(int count)
    {
        this._il.Emit(OpCodes.Ldloc, this._executed);
        this.Ld(count);
        this._il.Emit(OpCodes.Add);
        this._il.Emit(OpCodes.Ret);
    }

    void RecordPending()
    {
        if (this._pending is { } p)
        {
            this.Record(p.kind, p.size, p.carry);
        }
    }

    void ExitConst(uint eip, int count)
    {
        this.RecordPending();
        this.Flush();
        this._il.Emit(OpCodes.Ldarg_0);
        this.Ld(eip);
        this._il.Emit(OpCodes.Stfld, FEip);
        this.Return(count);
    }

    void ExitLocal(LocalBuilder eip, int count)
    {
        this.RecordPending();
        this.Flush();
        this._il.Emit(OpCodes.Ldarg_0);
        this._il.Emit(OpCodes.Ldloc, eip);
        this._il.Emit(OpCodes.Stfld, FEip);
        this.Return(count);
    }

    /// <summary>Pushes the effective address of the ModRM memory operand.</summary>
    void EA(Insn d, bool segment = true)
    {
        var il = this._il;
        bool any = false;
        if (d.Base >= 0)
        {
            this.LdR(d.Base);
            any = true;
        }
        if (d.Index >= 0)
        {
            this.LdR(d.Index);
            if (d.Scale != 0)
            {
                this.Ld(d.Scale);
                il.Emit(OpCodes.Shl);
            }
            if (any)
            {
                il.Emit(OpCodes.Add);
            }

            any = true;
        }
        if (d.Disp != 0 || !any)
        {
            this.Ld(d.Disp);
            if (any)
            {
                il.Emit(OpCodes.Add);
            }
        }
        if (segment)
        {
            this.Seg(d);
        }
    }

    void Seg(Insn d)
    {
        if (d.Seg == 0)
        {
            return;
        }

        this._il.Emit(OpCodes.Ldarg_0);
        this._il.Emit(OpCodes.Ldfld, d.Seg == 1 ? FFs : FGs);
        this._il.Emit(OpCodes.Add);
    }

    void LdPtr(void* p)
    {
        this._il.Emit(OpCodes.Ldc_I8, (long)p);
        this._il.Emit(OpCodes.Conv_U);
    }

    /// <summary>Pushes the value at _addr (size 1, 2 or 4).</summary>
    void ReadMem(int size, uint at)
    {
        var il = this._il;
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        if (size > 1)
        {
            il.Emit(OpCodes.Ldloc, this._addr);
            this.Ld(0xFFF);
            il.Emit(OpCodes.And);
            this.Ld(0x1000 - size);
            il.Emit(OpCodes.Bgt_Un, slow);
        }
        this.LdPtr(this._mem.PageTable);
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(12);
        il.Emit(OpCodes.Shr_Un);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldind_U1);
        il.Emit(OpCodes.Brfalse, slow);
        this.LdPtr(this._mem.Base);
        il.Emit(OpCodes.Ldloc, this._addr);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(size == 1 ? OpCodes.Ldind_U1 : size == 2 ? OpCodes.Ldind_U2 : OpCodes.Ldind_U4);
        il.Emit(OpCodes.Stloc, this._rv);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(at);
        this.CallHelper(size == 1 ? MRead8 : size == 2 ? MRead16 : MRead32);
        il.Emit(OpCodes.Stloc, this._rv);
        il.MarkLabel(done);
        il.Emit(OpCodes.Ldloc, this._rv);
    }

    /// <summary>Writes _wv to _addr (size 1, 2 or 4).</summary>
    void WriteMem(int size, uint at)
    {
        var il = this._il;
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        if (size > 1)
        {
            il.Emit(OpCodes.Ldloc, this._addr);
            this.Ld(0xFFF);
            il.Emit(OpCodes.And);
            this.Ld(0x1000 - size);
            il.Emit(OpCodes.Bgt_Un, slow);
        }
        this.LdPtr(this._mem.PageTable);
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(12);
        il.Emit(OpCodes.Shr_Un);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldind_U1);
        this.Ld((int)Memory.PageMapped);
        il.Emit(OpCodes.Bne_Un, slow);
        this.LdPtr(this._mem.Base);
        il.Emit(OpCodes.Ldloc, this._addr);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldloc, this._wv);
        il.Emit(size == 1 ? OpCodes.Stind_I1 : size == 2 ? OpCodes.Stind_I2 : OpCodes.Stind_I4);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, this._addr);
        il.Emit(OpCodes.Ldloc, this._wv);
        this.Ld(at);
        this.CallHelper(size == 1 ? MWrite8 : size == 2 ? MWrite16 : MWrite32);
        il.Emit(OpCodes.Brfalse, done);
        this.Ld(1);
        il.Emit(OpCodes.Stloc, this._smc);
        il.MarkLabel(done);
        this._wrote = true;
    }

    /// <summary>Pushes the ModRM operand (register or memory; for memory _addr keeps the address).</summary>
    void LoadE(Insn d, int size)
    {
        if (d.IsRegOperand)
        {
            if (size == 2)
            {
                this.LdR(d.Rm);
                this.Ld(0xFFFF);
                this._il.Emit(OpCodes.And);
            }
            else
            {
                this.LdReg(d.Rm, size);
            }

            return;
        }
        this.EA(d);
        this._il.Emit(OpCodes.Stloc, this._addr);
        this.ReadMem(size, d.Addr);
    }

    /// <summary>Pops a value into the ModRM operand; reuseAddr: _addr already holds the address (read-modify-write).</summary>
    void StoreE(Insn d, int size, bool reuseAddr = false)
    {
        if (d.IsRegOperand)
        {
            this.StReg(d.Rm, size);
            return;
        }
        this._il.Emit(OpCodes.Stloc, this._wv);
        if (!reuseAddr)
        {
            this.EA(d);
            this._il.Emit(OpCodes.Stloc, this._addr);
        }
        this.WriteMem(size, d.Addr);
    }

    /// <summary>Pushes ESP - 4 into _addr, writes _wv there, then updates ESP.</summary>
    void PushWv(uint at)
    {
        this.LdR(4);
        this.Ld(4);
        this._il.Emit(OpCodes.Sub);
        this._il.Emit(OpCodes.Stloc, this._addr);
        this.WriteMem(4, at);
        this._il.Emit(OpCodes.Ldloc, this._addr);
        this.StR(4);
    }

    /// <summary>Pops a dword into _t0 (ESP += 4 + extra).</summary>
    void PopT0(uint at, uint extra = 0)
    {
        this.LdR(4);
        this._il.Emit(OpCodes.Stloc, this._addr);
        this.ReadMem(4, at);
        this._il.Emit(OpCodes.Stloc, this._t0);
        this.LdR(4);
        this.Ld(4 + extra);
        this._il.Emit(OpCodes.Add);
        this.StR(4);
    }

    // ------------------------------------------------------------------ Flags

    /// <summary>_pres = _pa op _pb (op = ALU number 0..7), with the lazy record if the flags are live.</summary>
    void Alu(int op, int size, bool live)
    {
        var il = this._il;
        bool carry = op is 2 or 3; // ADC/SBB: the caller has put CF into _pc (LoadCarry) before the operands
        il.Emit(OpCodes.Ldloc, this._pa);
        il.Emit(OpCodes.Ldloc, this._pb);
        switch (op)
        {
            case 0: il.Emit(OpCodes.Add); break;
            case 1: il.Emit(OpCodes.Or); break;
            case 2: il.Emit(OpCodes.Add); il.Emit(OpCodes.Ldloc, this._pc); il.Emit(OpCodes.Add); break;
            case 3: il.Emit(OpCodes.Sub); il.Emit(OpCodes.Ldloc, this._pc); il.Emit(OpCodes.Sub); break;
            case 4: il.Emit(OpCodes.And); break;
            case 6: il.Emit(OpCodes.Xor); break;
            default: il.Emit(OpCodes.Sub); break; // SUB, CMP
        }
        if (size == 1)
        {
            this.Ld(0xFF);
            il.Emit(OpCodes.And);
        }
        il.Emit(OpCodes.Stloc, this._pres);
        int kind = op switch { 0 or 2 => LAdd, 3 or 5 or 7 => LSub, _ => LLogic };
        if (live)
        {
            this.Record(kind, size, carry);
            this._pending = null;
        }
        else
        {
            this._pending = (kind, size, carry);
        }

        this._prodKind = carry ? -1 : kind;
        this._prodSize = size;
    }

    void Record(int kind, int size, bool carry)
    {
        var il = this._il;
        void Set(FieldInfo f, Action value)
        {
            il.Emit(OpCodes.Ldarg_0);
            value();
            il.Emit(OpCodes.Stfld, f);
        }
        if (kind == KSzp)
        {
            Set(FLr, () => il.Emit(OpCodes.Ldloc, this._pres));
            Set(FLsign, () => this.Ld(size == 1 ? 0x80u : 0x80000000u));
            Set(FFv, () => il.Emit(OpCodes.Ldloc, this._pc));
            Set(FLazy, () => this.Ld(FlagsSZP));
            return;
        }
        if (kind is KInc or KDec)
        {
            Set(FLop, () => this.Ld(kind == KInc ? LAdd : LSub));
            Set(FLa, () => il.Emit(OpCodes.Ldloc, this._pa));
            Set(FLb, () => this.Ld(1));
            Set(FLc, () => this.Ld(0));
            Set(FLr, () => il.Emit(OpCodes.Ldloc, this._pres));
            Set(FLmask, () => this.Ld(size == 1 ? 0xFFu : 0xFFFFFFFFu));
            Set(FLsign, () => this.Ld(size == 1 ? 0x80u : 0x80000000u));
            Set(FFv, () => il.Emit(OpCodes.Ldloc, this._pc)); // CF (bit 0) kept from before
            Set(FLazy, () => this.Ld(AllArith & ~FlagCF));
            return;
        }
        Set(FLop, () => this.Ld(kind));
        if (kind != LLogic)
        {
            Set(FLa, () => il.Emit(OpCodes.Ldloc, this._pa));
            Set(FLb, () => il.Emit(OpCodes.Ldloc, this._pb));
            Set(FLc, () =>
            {
                if (carry)
                {
                    il.Emit(OpCodes.Ldloc, this._pc);
                }
                else
                {
                    this.Ld(0);
                }
            });
        }
        Set(FLr, () => il.Emit(OpCodes.Ldloc, this._pres));
        Set(FLmask, () => this.Ld(size == 1 ? 0xFFu : 0xFFFFFFFFu));
        Set(FLsign, () => this.Ld(size == 1 ? 0x80u : 0x80000000u));
        Set(FLazy, () => this.Ld(AllArith));
    }

    /// <summary>Puts CF (0 or 1) into _pc: from the locals of the last producer if known, else from the CPU.</summary>
    void LoadCarry()
    {
        var il = this._il;
        if (!this._fastCarry[this._cur])
        {
            il.Emit(OpCodes.Ldarg_0);
            this.CallHelper(MCarry);
        }
        else if (this._prodKind == LAdd)
        {
            il.Emit(OpCodes.Ldloc, this._pres);
            il.Emit(OpCodes.Ldloc, this._pa);
            il.Emit(OpCodes.Clt_Un);
        }
        else if (this._prodKind == LSub)
        {
            il.Emit(OpCodes.Ldloc, this._pa);
            il.Emit(OpCodes.Ldloc, this._pb);
            il.Emit(OpCodes.Clt_Un);
        }
        else if (this._prodKind == LLogic)
        {
            this.Ld(0);
        }
        else if (this._prodKind == KSzp)
        {
            il.Emit(OpCodes.Ldloc, this._pc);
            this.Ld(FlagCF);
            il.Emit(OpCodes.And);
        }
        else
        {
            il.Emit(OpCodes.Ldloc, this._pc); // KInc/KDec: already 0/1
        }

        il.Emit(OpCodes.Stloc, this._pc);
    }

    /// <summary>Records the flags of the producer just computed into the locals (or leaves them pending).</summary>
    void Produced(int kind, int size)
    {
        if (this._liveAfter[this._cur])
        {
            this.Record(kind, size, false);
            this._pending = null;
        }
        else
        {
            this._pending = (kind, size, false);
        }

        this._prodKind = kind;
        this._prodSize = size;
    }

    /// <summary>INC/DEC of the value on the stack (size 1 or 4); leaves the result on the stack.</summary>
    void IncDec(bool inc, int size)
    {
        var il = this._il;
        il.Emit(OpCodes.Stloc, this._t0);
        this.LoadCarry(); // reads the previous producer's locals: before _pa is overwritten
        il.Emit(OpCodes.Ldloc, this._t0);
        il.Emit(OpCodes.Stloc, this._pa);
        il.Emit(OpCodes.Ldloc, this._pa);
        this.Ld(1);
        il.Emit(inc ? OpCodes.Add : OpCodes.Sub);
        if (size == 1)
        {
            this.Ld(0xFF);
            il.Emit(OpCodes.And);
        }
        il.Emit(OpCodes.Stloc, this._pres);
        this.Produced(inc ? KInc : KDec, size);
        il.Emit(OpCodes.Ldloc, this._pres);
    }

    /// <summary>SHL/SHR/SAR (op 4..7) by a constant count of the value on the stack; leaves the result on the stack.</summary>
    void ShiftConst(int op, int count, int size)
    {
        var il = this._il;
        int bits = size * 8;
        uint m = size == 1 ? 0xFFu : 0xFFFFFFFFu, sb = size == 1 ? 0x80u : 0x80000000u;
        il.Emit(OpCodes.Stloc, this._pa);
        if (op is 4 or 6) // SHL: CF = last bit out, OF = MSB(result) ^ CF
        {
            il.Emit(OpCodes.Ldloc, this._pa);
            this.Ld(count);
            il.Emit(OpCodes.Shl);
            if (size == 1)
            {
                this.Ld(m);
                il.Emit(OpCodes.And);
            }
            il.Emit(OpCodes.Stloc, this._pres);
            il.Emit(OpCodes.Ldloc, this._pa);
            this.Ld(bits - count);
            il.Emit(OpCodes.Shr_Un);
            this.Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, this._t1);
            il.Emit(OpCodes.Ldloc, this._pres);
            this.Ld(bits - 1);
            il.Emit(OpCodes.Shr_Un);
            il.Emit(OpCodes.Ldloc, this._t1);
            il.Emit(OpCodes.Xor);
        }
        else if (op == 5) // SHR: OF = MSB(operand)
        {
            il.Emit(OpCodes.Ldloc, this._pa);
            this.Ld(count);
            il.Emit(OpCodes.Shr_Un);
            il.Emit(OpCodes.Stloc, this._pres);
            il.Emit(OpCodes.Ldloc, this._pa);
            this.Ld(count - 1);
            il.Emit(OpCodes.Shr_Un);
            this.Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, this._t1);
            il.Emit(OpCodes.Ldloc, this._pa);
            this.Ld(bits - 1);
            il.Emit(OpCodes.Shr_Un);
        }
        else // SAR: OF = 0
        {
            void Signed()
            {
                il.Emit(OpCodes.Ldloc, this._pa);
                if (size == 1)
                {
                    il.Emit(OpCodes.Conv_I1);
                }
            }
            Signed();
            this.Ld(count);
            il.Emit(OpCodes.Shr);
            if (size == 1)
            {
                this.Ld(m);
                il.Emit(OpCodes.And);
            }
            il.Emit(OpCodes.Stloc, this._pres);
            Signed();
            this.Ld(count - 1);
            il.Emit(OpCodes.Shr);
            this.Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, this._t1);
            this.Ld(0);
        }
        // stack: OF (0/1); _t1: CF (0/1)  ->  _pc = CF | OF << 11
        this.Ld(11);
        il.Emit(OpCodes.Shl);
        il.Emit(OpCodes.Ldloc, this._t1);
        il.Emit(OpCodes.Or);
        il.Emit(OpCodes.Stloc, this._pc);
        _ = sb;
        this.Produced(KSzp, size);
        il.Emit(OpCodes.Ldloc, this._pres);
    }

    /// <summary>32-bit IMUL of the two values on the stack; leaves the low half on the stack (CF = OF = overflow).</summary>
    void IMul32()
    {
        var il = this._il;
        il.Emit(OpCodes.Stloc, this._t1);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Ldloc, this._t1);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Stloc, this._l);
        il.Emit(OpCodes.Ldloc, this._l);
        il.Emit(OpCodes.Conv_U4);
        il.Emit(OpCodes.Stloc, this._pres);
        // overflow if the product does not fit into 32 signed bits
        il.Emit(OpCodes.Ldloc, this._l);
        il.Emit(OpCodes.Ldloc, this._l);
        il.Emit(OpCodes.Conv_I4);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Ceq);
        this.Ld(0);
        il.Emit(OpCodes.Ceq);
        this.Ld(FlagCF | FlagOF);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Stloc, this._pc);
        this.Produced(KSzp, 4);
        il.Emit(OpCodes.Ldloc, this._pres);
    }

    /// <summary>Pushes 1 if condition cc (0..15, as in Jcc) holds.</summary>
    void Cond(int cc)
    {
        var il = this._il;
        int c = cc >> 1;
        bool neg = (cc & 1) != 0;
        uint sign = this._prodSize == 1 ? 0x80u : 0x80000000u;
        void Pa() => il.Emit(OpCodes.Ldloc, this._pa);
        void Pb() => il.Emit(OpCodes.Ldloc, this._pb);
        void ResZero()
        {
            il.Emit(OpCodes.Ldloc, this._pres);
            this.Ld(0);
            il.Emit(OpCodes.Ceq);
        }
        void ResSign()
        {
            il.Emit(OpCodes.Ldloc, this._pres);
            this.Ld(sign);
            il.Emit(OpCodes.And);
            this.Ld(0);
            il.Emit(OpCodes.Cgt_Un);
        }
        void Not()
        {
            this.Ld(0);
            il.Emit(OpCodes.Ceq);
        }
        void Signed(Action load)
        {
            load();
            if (this._prodSize == 1)
            {
                il.Emit(OpCodes.Conv_I1);
            }
        }

        bool done = true;
        if (!this._fastCond[this._cur])
        {
            done = false;
        }
        else if (this._prodKind == LSub)
        {
            switch (c)
            {
                case 1: Pa(); Pb(); il.Emit(OpCodes.Clt_Un); break;
                case 2: ResZero(); break;
                case 3: Pa(); Pb(); il.Emit(OpCodes.Cgt_Un); Not(); break;
                case 4: ResSign(); break;
                case 6: Signed(Pa); Signed(Pb); il.Emit(OpCodes.Clt); break;
                case 7: Signed(Pa); Signed(Pb); il.Emit(OpCodes.Cgt); Not(); break;
                default: done = false; break;
            }
        }
        else if (this._prodKind == LLogic)
        {
            switch (c)
            {
                case 0: case 1: this.Ld(0); break;
                case 2: case 3: ResZero(); break;
                case 4: case 6: ResSign(); break;
                case 7: ResZero(); ResSign(); il.Emit(OpCodes.Or); break;
                default: done = false; break;
            }
        }
        else if (this._prodKind == KSzp)
        {
            void Pc(uint bit)
            {
                il.Emit(OpCodes.Ldloc, this._pc);
                this.Ld(bit);
                il.Emit(OpCodes.And);
                this.Ld(0);
                il.Emit(OpCodes.Cgt_Un);
            }
            switch (c)
            {
                case 0: Pc(FlagOF); break;
                case 1: Pc(FlagCF); break;
                case 2: ResZero(); break;
                case 3: Pc(FlagCF); ResZero(); il.Emit(OpCodes.Or); break;
                case 4: ResSign(); break;
                default: done = false; break;
            }
        }
        else if (this._prodKind is KInc or KDec)
        {
            switch (c)
            {
                case 1: il.Emit(OpCodes.Ldloc, this._pc); break;
                case 2: ResZero(); break;
                case 4: ResSign(); break;
                default: done = false; break;
            }
        }
        else if (this._prodKind == LAdd)
        {
            switch (c)
            {
                case 1: il.Emit(OpCodes.Ldloc, this._pres); Pa(); il.Emit(OpCodes.Clt_Un); break;
                case 2: ResZero(); break;
                case 4: ResSign(); break;
                default: done = false; break;
            }
        }
        else
        {
            done = false;
        }

        if (!done)
        {
            il.Emit(OpCodes.Ldarg_0);
            this.Ld(cc);
            this.CallHelper(MCond); // includes the negation
            return;
        }
        if (neg)
        {
            Not();
        }
    }

    // ------------------------------------------------------------------ Instructions

    void EmitFallback(Insn d, int i, bool end, bool flush, bool reload)
    {
        var il = this._il;
        if (flush)
        {
            this.Flush();
        }

        il.Emit(OpCodes.Ldarg_0);
        this.Ld(d.Addr);
        il.Emit(OpCodes.Call, MStep);
        if (end)
        {
            this.Return(i + 1);
            return;
        }
        var cont = il.DefineLabel();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, FEip);
        this.Ld(d.Next);
        il.Emit(OpCodes.Beq, cont);
        this.Return(i + 1); // unexpected jump: the interpreter already stored everything
        il.MarkLabel(cont);
        if (reload)
        {
            this.Reload();
        }

        this._prodKind = -1;
        this._pending = null;
    }

    /// <summary>Takes a branch to target (inside the block if possible).</summary>
    void Jump(uint target, int i)
    {
        var il = this._il;
        if (this._index.TryGetValue(target, out int k))
        {
            if (k <= i)
            {
                // Back edge: count the loop and return to the dispatcher now and then
                il.Emit(OpCodes.Ldloc, this._executed);
                this.Ld(i - k + 1);
                il.Emit(OpCodes.Add);
                il.Emit(OpCodes.Stloc, this._executed);
                var go = il.DefineLabel();
                il.Emit(OpCodes.Ldloc, this._executed);
                this.Ld(LoopBudget);
                il.Emit(OpCodes.Blt, go);
                this.ExitConst(target, 0);
                il.MarkLabel(go);
            }
            il.Emit(OpCodes.Br, this._labels[k]);
            return;
        }
        this.ExitConst(target, i + 1);
    }

    /// <summary>Emits a translated instruction; returns true if the linear path ends here.</summary>
    bool EmitNative(Insn d, int i)
    {
        var il = this._il;
        bool live = this._liveAfter[i];
        byte op = d.Op;
        if (IsXmmMove(d))
        {
            this.EmitXmmMove(d);
            return false;
        }

        if (op < 0x40 && op != 0x0F)
        {
            int alu = op >> 3, form = op & 7;
            int size = (form & 1) == 0 ? 1 : 4;
            if (alu is 2 or 3)
            {
                this.LoadCarry();
            }

            switch (form)
            {
                case 0:
                case 1:
                    this.LoadE(d, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, this._pres);
                        this.StoreE(d, size, reuseAddr: true);
                    }
                    return false;
                case 2:
                case 3:
                    this.LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.LoadE(d, size);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, this._pres);
                        this.StReg(d.Reg, size);
                    }
                    return false;
                default: // 4: AL, imm8; 5: EAX, imm32
                    this.LdReg(0, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.Ld(d.Imm);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, this._pres);
                        this.StReg(0, size);
                    }
                    return false;
            }
        }

        switch (op)
        {
            case >= 0x40 and <= 0x4F:
                {
                    int r = op & 7;
                    this.LdR(r);
                    this.IncDec(op < 0x48, 4);
                    this.StR(r);
                    return false;
                }
            case >= 0x50 and <= 0x57:
                this.LdR(op - 0x50); il.Emit(OpCodes.Stloc, this._wv); this.PushWv(d.Addr); return false;
            case >= 0x58 and <= 0x5F:
                this.PopT0(d.Addr); il.Emit(OpCodes.Ldloc, this._t0); this.StR(op - 0x58); return false;
            case 0x68: this.Ld(d.Imm); il.Emit(OpCodes.Stloc, this._wv); this.PushWv(d.Addr); return false;
            case 0x6A: this.Ld((uint)(sbyte)d.Imm); il.Emit(OpCodes.Stloc, this._wv); this.PushWv(d.Addr); return false;
            case 0x69:
            case 0x6B:
                this.LoadE(d, 4);
                this.Ld(op == 0x6B ? (uint)(sbyte)d.Imm : d.Imm);
                this.IMul32();
                this.StR(d.Reg);
                return false;
            case >= 0x70 and <= 0x7F:
                return this.EmitJcc(d, i, op - 0x70);
            case 0x80:
            case 0x81:
            case 0x83:
                {
                    int size = op == 0x80 ? 1 : 4;
                    if (d.Reg is 2 or 3)
                    {
                        this.LoadCarry();
                    }

                    this.LoadE(d, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.Ld(op == 0x83 ? (uint)(sbyte)d.Imm : d.Imm);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(d.Reg, size, live);
                    if (d.Reg != 7)
                    {
                        il.Emit(OpCodes.Ldloc, this._pres);
                        this.StoreE(d, size, reuseAddr: true);
                    }
                    return false;
                }
            case 0x84:
            case 0x85:
                {
                    int size = op == 0x84 ? 1 : 4;
                    this.LoadE(d, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(4, size, live);
                    return false;
                }
            case 0xA8:
            case 0xA9:
                {
                    int size = op == 0xA8 ? 1 : 4;
                    this.LdReg(0, size);
                    il.Emit(OpCodes.Stloc, this._pa);
                    this.Ld(d.Imm);
                    il.Emit(OpCodes.Stloc, this._pb);
                    this.Alu(4, size, live);
                    return false;
                }
            case 0x87: // XCHG reg, reg
                this.LdR(d.Rm);
                il.Emit(OpCodes.Stloc, this._t0);
                this.LdR(d.Reg);
                this.StR(d.Rm);
                il.Emit(OpCodes.Ldloc, this._t0);
                this.StR(d.Reg);
                return false;
            case 0x88: this.LdR8(d.Reg); this.StoreE(d, 1); return false;
            case 0x89: this.LdR(d.Reg); this.StoreE(d, 4); return false;
            case 0x8A: this.LoadE(d, 1); this.StR8(d.Reg); return false;
            case 0x8B: this.LoadE(d, 4); this.StR(d.Reg); return false;
            case 0x8D: this.EA(d, segment: false); this.StR(d.Reg); return false;
            case 0x8F: // POP r/m32 (the address uses the incremented ESP)
                this.PopT0(d.Addr); il.Emit(OpCodes.Ldloc, this._t0); this.StoreE(d, 4); return false;
            case 0x90: return false;
            case >= 0x91 and <= 0x97:
                {
                    int r = op - 0x90;
                    this.LdR(r);
                    il.Emit(OpCodes.Stloc, this._t0);
                    this.LdR(0);
                    this.StR(r);
                    il.Emit(OpCodes.Ldloc, this._t0);
                    this.StR(0);
                    return false;
                }
            case 0x98: this.LdR(0); il.Emit(OpCodes.Conv_I2); this.StR(0); return false;                         // CWDE
            case 0x99: this.LdR(0); this.Ld(31); il.Emit(OpCodes.Shr); this.StR(2); return false;                     // CDQ
            case 0xA0:
            case 0xA1:
                {
                    int size = op == 0xA0 ? 1 : 4;
                    this.Ld(d.Imm);
                    this.Seg(d);
                    il.Emit(OpCodes.Stloc, this._addr);
                    this.ReadMem(size, d.Addr);
                    this.StReg(0, size);
                    return false;
                }
            case 0xA2:
            case 0xA3:
                {
                    int size = op == 0xA2 ? 1 : 4;
                    this.LdReg(0, size);
                    il.Emit(OpCodes.Stloc, this._wv);
                    this.Ld(d.Imm);
                    this.Seg(d);
                    il.Emit(OpCodes.Stloc, this._addr);
                    this.WriteMem(size, d.Addr);
                    return false;
                }
            case >= 0xB0 and <= 0xB7: this.Ld(d.Imm); this.StR8(op - 0xB0); return false;
            case >= 0xB8 and <= 0xBF: this.Ld(d.Imm); this.StR(op - 0xB8); return false;
            case 0xC0:
            case 0xC1:
            case 0xD0:
            case 0xD1:
            case 0xD2:
            case 0xD3:
                {
                    int size = (op & 1) == 0 ? 1 : 4;
                    int count = ShiftCount(d);
                    if (count > 0)
                    {
                        this.LoadE(d, size);
                        this.ShiftConst(d.Reg, count, size);
                        this.StoreE(d, size, reuseAddr: true);
                        return false;
                    }
                    this.LoadE(d, size);
                    il.Emit(OpCodes.Stloc, this._t0);
                    il.Emit(OpCodes.Ldarg_0);
                    this.Ld(d.Reg);
                    il.Emit(OpCodes.Ldloc, this._t0);
                    if (op <= 0xC1)
                    {
                        this.Ld(d.Imm);
                    }
                    else if (op <= 0xD1)
                    {
                        this.Ld(1);
                    }
                    else
                    {
                        this.LdR(1);
                        this.Ld(0xFF);
                        il.Emit(OpCodes.And);
                    }
                    this.Ld(size);
                    this.CallHelper(MShift);
                    this.StoreE(d, size, reuseAddr: true);
                    this._prodKind = -1;
                    return false;
                }
            case 0xC2:
            case 0xC3:
                this.PopT0(d.Addr, op == 0xC2 ? d.Imm : 0);
                this.ExitLocal(this._t0, i + 1);
                return true;
            case 0xC6: this.Ld(d.Imm); this.StoreE(d, 1); return false;
            case 0xC7: this.Ld(d.Imm); this.StoreE(d, 4); return false;
            case 0xC9: // LEAVE
                this.LdR(5);
                this.StR(4);
                this.PopT0(d.Addr);
                il.Emit(OpCodes.Ldloc, this._t0);
                this.StR(5);
                return false;
            case 0xE8:
                this.Ld(d.Next);
                il.Emit(OpCodes.Stloc, this._wv);
                this.PushWv(d.Addr);
                this.ExitConst(BranchTarget(d), i + 1);
                return true;
            case 0xE9:
            case 0xEB:
                this.Jump(BranchTarget(d), i);
                return true;
            case 0xF6:
            case 0xF7:
                {
                    int size = op == 0xF6 ? 1 : 4;
                    switch (d.Reg)
                    {
                        case 0:
                        case 1: // TEST r/m, imm
                            this.LoadE(d, size);
                            il.Emit(OpCodes.Stloc, this._pa);
                            this.Ld(d.Imm);
                            il.Emit(OpCodes.Stloc, this._pb);
                            this.Alu(4, size, live);
                            return false;
                        case 2: // NOT
                            this.LoadE(d, size);
                            il.Emit(OpCodes.Not);
                            this.StoreE(d, size, reuseAddr: true);
                            return false;
                        default: // 3: NEG = 0 - v (CF = v != 0, as SUB computes it)
                            this.LoadE(d, size);
                            il.Emit(OpCodes.Stloc, this._pb);
                            this.Ld(0);
                            il.Emit(OpCodes.Stloc, this._pa);
                            this.Alu(5, size, live);
                            il.Emit(OpCodes.Ldloc, this._pres);
                            this.StoreE(d, size, reuseAddr: true);
                            return false;
                    }
                }
            case 0xFE:
            case 0xFF:
                {
                    int size = op == 0xFE ? 1 : 4;
                    switch (d.Reg)
                    {
                        case 0:
                        case 1:
                            this.LoadE(d, size);
                            this.IncDec(d.Reg == 0, size);
                            this.StoreE(d, size, reuseAddr: true);
                            return false;
                        case 2: // CALL r/m32
                            this.LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, this._t1);
                            this.Ld(d.Next);
                            il.Emit(OpCodes.Stloc, this._wv);
                            this.PushWv(d.Addr);
                            this.ExitLocal(this._t1, i + 1);
                            return true;
                        case 4: // JMP r/m32
                            this.LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, this._t1);
                            this.ExitLocal(this._t1, i + 1);
                            return true;
                        default: // 6: PUSH r/m32
                            this.LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, this._wv);
                            this.PushWv(d.Addr);
                            return false;
                    }
                }
            case 0x0F:
                {
                    byte op2 = d.Op2;
                    switch (op2)
                    {
                        case >= 0x80 and <= 0x8F:
                            return this.EmitJcc(d, i, op2 - 0x80);
                        case >= 0x90 and <= 0x9F:
                            this.Cond(op2 - 0x90);
                            this.StoreE(d, 1);
                            return false;
                        case >= 0x40 and <= 0x4F:
                            {
                                this.LoadE(d, 4);
                                il.Emit(OpCodes.Stloc, this._t0);
                                var skip = il.DefineLabel();
                                this.Cond(op2 - 0x40);
                                il.Emit(OpCodes.Brfalse, skip);
                                il.Emit(OpCodes.Ldloc, this._t0);
                                this.StR(d.Reg);
                                il.MarkLabel(skip);
                                return false;
                            }
                        case 0xB6: this.LoadE(d, 1); this.StR(d.Reg); return false;
                        case 0xB7: this.LoadE(d, 2); this.StR(d.Reg); return false;
                        case 0xBE: this.LoadE(d, 1); il.Emit(OpCodes.Conv_I1); this.StR(d.Reg); return false;
                        case 0xBF: this.LoadE(d, 2); il.Emit(OpCodes.Conv_I2); this.StR(d.Reg); return false;
                        case 0xAF:
                            this.LoadE(d, 4);
                            this.LdR(d.Reg);
                            this.IMul32();
                            this.StR(d.Reg);
                            return false;
                    }
                    break;
                }
        }
        throw new InvalidOperationException($"No translation for opcode {op:X2} at 0x{d.Addr:X8}");
    }

    /// <summary>Pushes the address of XMM register r's 16 bytes (managed pointer into X86Cpu._xmm).</summary>
    void LdXmmRef(int r)
    {
        this._il.Emit(OpCodes.Ldarg_0);
        this._il.Emit(OpCodes.Ldfld, FXmm);
        this.Ld(r * 16);
        this._il.Emit(OpCodes.Ldelema, typeof(byte));
    }

    void EmitXmmMove(Insn d)
    {
        var il = this._il;
        bool load = d.Op2 is 0x6F or 0x28 or 0x10;
        int xr = d.Reg;
        if (d.IsRegOperand)
        {
            il.Emit(OpCodes.Ldarg_0);
            if (load)
            {
                this.Ld(xr);
                this.Ld(d.Rm);
            }
            else
            {
                this.Ld(d.Rm);
                this.Ld(xr);
            }
            this.CallHelper(MXmmMove);
            return;
        }
        this.EA(d);
        il.Emit(OpCodes.Stloc, this._addr);
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        // fast path: all 16 bytes on one mapped page (written pages must not hold compiled code)
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(0xFFF);
        il.Emit(OpCodes.And);
        this.Ld(0xFF0);
        il.Emit(OpCodes.Bgt_Un, slow);
        this.LdPtr(this._mem.PageTable);
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(12);
        il.Emit(OpCodes.Shr_Un);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldind_U1);
        if (load)
        {
            il.Emit(OpCodes.Brfalse, slow);
        }
        else
        {
            this.Ld((int)Memory.PageMapped);
            il.Emit(OpCodes.Bne_Un, slow);
        }
        if (load)
        {
            this.LdXmmRef(xr);
            this.LdPtr(this._mem.Base);
            il.Emit(OpCodes.Ldloc, this._addr);
            il.Emit(OpCodes.Conv_U);
            il.Emit(OpCodes.Add);
        }
        else
        {
            this.LdPtr(this._mem.Base);
            il.Emit(OpCodes.Ldloc, this._addr);
            il.Emit(OpCodes.Conv_U);
            il.Emit(OpCodes.Add);
            this.LdXmmRef(xr);
        }
        this.Ld(16);
        il.Emit(OpCodes.Unaligned, (byte)1);
        il.Emit(OpCodes.Cpblk);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, this._addr);
        this.Ld(xr);
        this.Ld(d.Addr);
        if (load)
        {
            this.CallHelper(MXmmLoad);
        }
        else
        {
            this.CallHelper(MXmmStore);
            il.Emit(OpCodes.Brfalse, done);
            this.Ld(1);
            il.Emit(OpCodes.Stloc, this._smc);
        }
        il.MarkLabel(done);
        if (!load)
        {
            this._wrote = true;
        }
    }

    bool EmitJcc(Insn d, int i, int cc)
    {
        var il = this._il;
        var notTaken = il.DefineLabel();
        this.Cond(cc);
        il.Emit(OpCodes.Brfalse, notTaken);
        this.Jump(BranchTarget(d), i);
        il.MarkLabel(notTaken);
        return false;
    }
}
