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

    public BlockCompiler(Memory mem) => _mem = mem;

    /// <summary>The instructions of the last compiled block.</summary>
    public IReadOnlyList<Insn> Insns => _insns;

    // ------------------------------------------------------------------ Planning

    /// <summary>Decodes the block at <paramref name="start"/>; null if nothing worth compiling.</summary>
    List<Insn>? Plan(uint start, Func<uint, bool> allowed)
    {
        var list = new List<Insn>();
        uint p = start;
        while (list.Count < MaxInsns && allowed(p))
        {
            var d = Decoder.Decode(_mem, p);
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
        var list = Plan(start, allowed);
        if (list == null)
        {
            return null;
        }

        _insns = list;
        int n = list.Count;
        _index = new Dictionary<uint, int>(n);
        for (int i = 0; i < n; i++)
        {
            _index[list[i].Addr] = i;
        }

        // Instructions that are reached by a jump inside the block
        var targets = new HashSet<int>();
        foreach (var d in list)
        {
            if (d.Kind is InsnKind.Native or InsnKind.NativeEnd && IsRelBranch(d) && _index.TryGetValue(BranchTarget(d), out int k))
            {
                targets.Add(k);
            }
        }

        // Conditions that can be evaluated from the operands of the last producer in IL locals (no flag record)
        _fastCond = new bool[n];
        _fastCarry = new bool[n];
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
                _fastCond[i] = FastCond(pk, cc >> 1);
            }

            if (ReadsCarry(d))
            {
                _fastCarry[i] = CarryKnown(pk);
            }

            pk = ProducerKind(d, pk);
        }

        // Flag liveness over the block's control flow (loops included): a producer writes the lazy record only if a
        // path from it reaches an instruction that reads the fields, or leaves the block, before the flags are
        // overwritten. A producer whose record is skipped stays "pending" and is recorded on early exits.
        _liveAfter = new bool[n];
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
                    outLive |= !(d.Op is 0xE9 or 0xEB) || !_index.TryGetValue(BranchTarget(d), out int t) || liveIn[t];
                }

                if (d.Kind == InsnKind.Native && CondCode(d) >= 0 && IsRelBranch(d))
                {
                    outLive |= !_index.TryGetValue(BranchTarget(d), out int t) || liveIn[t];
                }

                bool reads = (d.Flags & FlagUse.Read) != 0 && !_fastCond[i] && !_fastCarry[i];
                bool writes = (d.Flags & FlagUse.Write) != 0;
                bool inLive = reads || (!writes && outLive);
                if (outLive != _liveAfter[i] || inLive != liveIn[i])
                {
                    changed = true;
                }

                _liveAfter[i] = outLive;
                liveIn[i] = inLive;
            }
        }

        var dm = new DynamicMethod($"x86_{start:X8}", typeof(int), [T], T, skipVisibility: true);
        _il = dm.GetILGenerator();
        var il = _il;
        for (int r = 0; r < 8; r++)
        {
            _r[r] = il.DeclareLocal(typeof(uint));
        }

        _regs = il.DeclareLocal(typeof(uint[]));
        _executed = il.DeclareLocal(typeof(int));
        _addr = il.DeclareLocal(typeof(uint));
        _wv = il.DeclareLocal(typeof(uint));
        _rv = il.DeclareLocal(typeof(uint));
        _t0 = il.DeclareLocal(typeof(uint));
        _t1 = il.DeclareLocal(typeof(uint));
        _pa = il.DeclareLocal(typeof(uint));
        _pb = il.DeclareLocal(typeof(uint));
        _pc = il.DeclareLocal(typeof(uint));
        _pres = il.DeclareLocal(typeof(uint));
        _smc = il.DeclareLocal(typeof(bool));
        _l = il.DeclareLocal(typeof(long));
        _labels = new Label[n];
        for (int i = 0; i < n; i++)
        {
            _labels[i] = il.DefineLabel();
        }

        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, FR);
        il.Emit(OpCodes.Stloc, _regs);
        Reload();
        _prodKind = -1;
        _pending = null;

        bool ended = false;
        for (int i = 0; i < n; i++)
        {
            var d = list[i];
            il.MarkLabel(_labels[i]);
            if (targets.Contains(i))
            {
                _prodKind = -1;
                _pending = null;
            }
            _cur = i;
            _wrote = false;
            ended = false;
            switch (d.Kind)
            {
                case InsnKind.Fallback:
                    {
                        // Runs of interpreted instructions store and reload the registers only once
                        bool flush = i == 0 || list[i - 1].Kind != InsnKind.Fallback || targets.Contains(i);
                        bool reload = i + 1 >= n || list[i + 1].Kind is not (InsnKind.Fallback or InsnKind.FallbackEnd) || targets.Contains(i + 1);
                        EmitFallback(d, i, end: false, flush, reload);
                        break;
                    }
                case InsnKind.FallbackEnd:
                    EmitFallback(d, i, end: true, flush: i == 0 || list[i - 1].Kind != InsnKind.Fallback || targets.Contains(i), reload: false);
                    ended = true;
                    break;
                default:
                    ended = EmitNative(d, i);
                    if (_wrote && !ended)
                    {
                        var go = il.DefineLabel();
                        il.Emit(OpCodes.Ldloc, _smc);
                        il.Emit(OpCodes.Brfalse, go);
                        ExitConst(d.Next, i + 1); // the instruction changed compiled code: continue outside
                        il.MarkLabel(go);
                    }
                    break;
            }
        }
        if (!ended)
        {
            ExitConst(list[n - 1].Next, n);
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

    void Ld(uint v) => _il.Emit(OpCodes.Ldc_I4, (int)v);
    void Ld(int v) => _il.Emit(OpCodes.Ldc_I4, v);
    void LdR(int r) => _il.Emit(OpCodes.Ldloc, _r[r]);
    void StR(int r) => _il.Emit(OpCodes.Stloc, _r[r]);

    /// <summary>Pushes the 8-bit register r (AL, CL, DL, BL, AH, CH, DH, BH).</summary>
    void LdR8(int r)
    {
        LdR(r & 3);
        if (r >= 4)
        {
            Ld(8);
            _il.Emit(OpCodes.Shr_Un);
        }
        Ld(0xFF);
        _il.Emit(OpCodes.And);
    }

    /// <summary>Pops a value into the 8-bit register r.</summary>
    void StR8(int r)
    {
        var il = _il;
        il.Emit(OpCodes.Stloc, _t1);
        int shift = r >= 4 ? 8 : 0;
        LdR(r & 3);
        Ld(~(0xFFu << shift));
        il.Emit(OpCodes.And);
        il.Emit(OpCodes.Ldloc, _t1);
        Ld(0xFF);
        il.Emit(OpCodes.And);
        if (shift != 0)
        {
            Ld(8);
            il.Emit(OpCodes.Shl);
        }
        il.Emit(OpCodes.Or);
        StR(r & 3);
    }

    void LdReg(int r, int size)
    {
        if (size == 1)
        {
            LdR8(r);
        }
        else
        {
            LdR(r);
        }
    }

    void StReg(int r, int size)
    {
        if (size == 1)
        {
            StR8(r);
        }
        else
        {
            StR(r);
        }
    }

    void Flush()
    {
        for (int r = 0; r < 8; r++)
        {
            _il.Emit(OpCodes.Ldloc, _regs);
            Ld(r);
            LdR(r);
            _il.Emit(OpCodes.Stelem_I4);
        }
    }

    void Reload()
    {
        for (int r = 0; r < 8; r++)
        {
            _il.Emit(OpCodes.Ldloc, _regs);
            Ld(r);
            _il.Emit(OpCodes.Ldelem_U4);
            StR(r);
        }
    }

    /// <summary>
    /// Calls a CPU helper whose arguments are on the stack. The registers are stored before and reloaded after the
    /// call, so no register local is live across a call: the .NET JIT can then keep them in host registers (values
    /// live across calls would need callee-saved registers, of which there are too few, and get spilled everywhere).
    /// </summary>
    void CallHelper(MethodInfo m)
    {
        Flush();
        _il.Emit(OpCodes.Call, m);
        Reload();
    }

    void Return(int count)
    {
        _il.Emit(OpCodes.Ldloc, _executed);
        Ld(count);
        _il.Emit(OpCodes.Add);
        _il.Emit(OpCodes.Ret);
    }

    void RecordPending()
    {
        if (_pending is { } p)
        {
            Record(p.kind, p.size, p.carry);
        }
    }

    void ExitConst(uint eip, int count)
    {
        RecordPending();
        Flush();
        _il.Emit(OpCodes.Ldarg_0);
        Ld(eip);
        _il.Emit(OpCodes.Stfld, FEip);
        Return(count);
    }

    void ExitLocal(LocalBuilder eip, int count)
    {
        RecordPending();
        Flush();
        _il.Emit(OpCodes.Ldarg_0);
        _il.Emit(OpCodes.Ldloc, eip);
        _il.Emit(OpCodes.Stfld, FEip);
        Return(count);
    }

    /// <summary>Pushes the effective address of the ModRM memory operand.</summary>
    void EA(Insn d, bool segment = true)
    {
        var il = _il;
        bool any = false;
        if (d.Base >= 0)
        {
            LdR(d.Base);
            any = true;
        }
        if (d.Index >= 0)
        {
            LdR(d.Index);
            if (d.Scale != 0)
            {
                Ld(d.Scale);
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
            Ld(d.Disp);
            if (any)
            {
                il.Emit(OpCodes.Add);
            }
        }
        if (segment)
        {
            Seg(d);
        }
    }

    void Seg(Insn d)
    {
        if (d.Seg == 0)
        {
            return;
        }

        _il.Emit(OpCodes.Ldarg_0);
        _il.Emit(OpCodes.Ldfld, d.Seg == 1 ? FFs : FGs);
        _il.Emit(OpCodes.Add);
    }

    void LdPtr(void* p)
    {
        _il.Emit(OpCodes.Ldc_I8, (long)p);
        _il.Emit(OpCodes.Conv_U);
    }

    /// <summary>Pushes the value at _addr (size 1, 2 or 4).</summary>
    void ReadMem(int size, uint at)
    {
        var il = _il;
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        if (size > 1)
        {
            il.Emit(OpCodes.Ldloc, _addr);
            Ld(0xFFF);
            il.Emit(OpCodes.And);
            Ld(0x1000 - size);
            il.Emit(OpCodes.Bgt_Un, slow);
        }
        LdPtr(_mem.PageTable);
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(12);
        il.Emit(OpCodes.Shr_Un);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldind_U1);
        il.Emit(OpCodes.Brfalse, slow);
        LdPtr(_mem.Base);
        il.Emit(OpCodes.Ldloc, _addr);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(size == 1 ? OpCodes.Ldind_U1 : size == 2 ? OpCodes.Ldind_U2 : OpCodes.Ldind_U4);
        il.Emit(OpCodes.Stloc, _rv);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(at);
        CallHelper(size == 1 ? MRead8 : size == 2 ? MRead16 : MRead32);
        il.Emit(OpCodes.Stloc, _rv);
        il.MarkLabel(done);
        il.Emit(OpCodes.Ldloc, _rv);
    }

    /// <summary>Writes _wv to _addr (size 1, 2 or 4).</summary>
    void WriteMem(int size, uint at)
    {
        var il = _il;
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        if (size > 1)
        {
            il.Emit(OpCodes.Ldloc, _addr);
            Ld(0xFFF);
            il.Emit(OpCodes.And);
            Ld(0x1000 - size);
            il.Emit(OpCodes.Bgt_Un, slow);
        }
        LdPtr(_mem.PageTable);
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(12);
        il.Emit(OpCodes.Shr_Un);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldind_U1);
        Ld((int)Memory.PageMapped);
        il.Emit(OpCodes.Bne_Un, slow);
        LdPtr(_mem.Base);
        il.Emit(OpCodes.Ldloc, _addr);
        il.Emit(OpCodes.Conv_U);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ldloc, _wv);
        il.Emit(size == 1 ? OpCodes.Stind_I1 : size == 2 ? OpCodes.Stind_I2 : OpCodes.Stind_I4);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, _addr);
        il.Emit(OpCodes.Ldloc, _wv);
        Ld(at);
        CallHelper(size == 1 ? MWrite8 : size == 2 ? MWrite16 : MWrite32);
        il.Emit(OpCodes.Brfalse, done);
        Ld(1);
        il.Emit(OpCodes.Stloc, _smc);
        il.MarkLabel(done);
        _wrote = true;
    }

    /// <summary>Pushes the ModRM operand (register or memory; for memory _addr keeps the address).</summary>
    void LoadE(Insn d, int size)
    {
        if (d.IsRegOperand)
        {
            if (size == 2)
            {
                LdR(d.Rm);
                Ld(0xFFFF);
                _il.Emit(OpCodes.And);
            }
            else
            {
                LdReg(d.Rm, size);
            }

            return;
        }
        EA(d);
        _il.Emit(OpCodes.Stloc, _addr);
        ReadMem(size, d.Addr);
    }

    /// <summary>Pops a value into the ModRM operand; reuseAddr: _addr already holds the address (read-modify-write).</summary>
    void StoreE(Insn d, int size, bool reuseAddr = false)
    {
        if (d.IsRegOperand)
        {
            StReg(d.Rm, size);
            return;
        }
        _il.Emit(OpCodes.Stloc, _wv);
        if (!reuseAddr)
        {
            EA(d);
            _il.Emit(OpCodes.Stloc, _addr);
        }
        WriteMem(size, d.Addr);
    }

    /// <summary>Pushes ESP - 4 into _addr, writes _wv there, then updates ESP.</summary>
    void PushWv(uint at)
    {
        LdR(4);
        Ld(4);
        _il.Emit(OpCodes.Sub);
        _il.Emit(OpCodes.Stloc, _addr);
        WriteMem(4, at);
        _il.Emit(OpCodes.Ldloc, _addr);
        StR(4);
    }

    /// <summary>Pops a dword into _t0 (ESP += 4 + extra).</summary>
    void PopT0(uint at, uint extra = 0)
    {
        LdR(4);
        _il.Emit(OpCodes.Stloc, _addr);
        ReadMem(4, at);
        _il.Emit(OpCodes.Stloc, _t0);
        LdR(4);
        Ld(4 + extra);
        _il.Emit(OpCodes.Add);
        StR(4);
    }

    // ------------------------------------------------------------------ Flags

    /// <summary>_pres = _pa op _pb (op = ALU number 0..7), with the lazy record if the flags are live.</summary>
    void Alu(int op, int size, bool live)
    {
        var il = _il;
        bool carry = op is 2 or 3; // ADC/SBB: the caller has put CF into _pc (LoadCarry) before the operands
        il.Emit(OpCodes.Ldloc, _pa);
        il.Emit(OpCodes.Ldloc, _pb);
        switch (op)
        {
            case 0: il.Emit(OpCodes.Add); break;
            case 1: il.Emit(OpCodes.Or); break;
            case 2: il.Emit(OpCodes.Add); il.Emit(OpCodes.Ldloc, _pc); il.Emit(OpCodes.Add); break;
            case 3: il.Emit(OpCodes.Sub); il.Emit(OpCodes.Ldloc, _pc); il.Emit(OpCodes.Sub); break;
            case 4: il.Emit(OpCodes.And); break;
            case 6: il.Emit(OpCodes.Xor); break;
            default: il.Emit(OpCodes.Sub); break; // SUB, CMP
        }
        if (size == 1)
        {
            Ld(0xFF);
            il.Emit(OpCodes.And);
        }
        il.Emit(OpCodes.Stloc, _pres);
        int kind = op switch { 0 or 2 => LAdd, 3 or 5 or 7 => LSub, _ => LLogic };
        if (live)
        {
            Record(kind, size, carry);
            _pending = null;
        }
        else
        {
            _pending = (kind, size, carry);
        }

        _prodKind = carry ? -1 : kind;
        _prodSize = size;
    }

    void Record(int kind, int size, bool carry)
    {
        var il = _il;
        void Set(FieldInfo f, Action value)
        {
            il.Emit(OpCodes.Ldarg_0);
            value();
            il.Emit(OpCodes.Stfld, f);
        }
        if (kind == KSzp)
        {
            Set(FLr, () => il.Emit(OpCodes.Ldloc, _pres));
            Set(FLsign, () => Ld(size == 1 ? 0x80u : 0x80000000u));
            Set(FFv, () => il.Emit(OpCodes.Ldloc, _pc));
            Set(FLazy, () => Ld(FlagsSZP));
            return;
        }
        if (kind is KInc or KDec)
        {
            Set(FLop, () => Ld(kind == KInc ? LAdd : LSub));
            Set(FLa, () => il.Emit(OpCodes.Ldloc, _pa));
            Set(FLb, () => Ld(1));
            Set(FLc, () => Ld(0));
            Set(FLr, () => il.Emit(OpCodes.Ldloc, _pres));
            Set(FLmask, () => Ld(size == 1 ? 0xFFu : 0xFFFFFFFFu));
            Set(FLsign, () => Ld(size == 1 ? 0x80u : 0x80000000u));
            Set(FFv, () => il.Emit(OpCodes.Ldloc, _pc)); // CF (bit 0) kept from before
            Set(FLazy, () => Ld(AllArith & ~FlagCF));
            return;
        }
        Set(FLop, () => Ld(kind));
        if (kind != LLogic)
        {
            Set(FLa, () => il.Emit(OpCodes.Ldloc, _pa));
            Set(FLb, () => il.Emit(OpCodes.Ldloc, _pb));
            Set(FLc, () =>
            {
                if (carry)
                {
                    il.Emit(OpCodes.Ldloc, _pc);
                }
                else
                {
                    Ld(0);
                }
            });
        }
        Set(FLr, () => il.Emit(OpCodes.Ldloc, _pres));
        Set(FLmask, () => Ld(size == 1 ? 0xFFu : 0xFFFFFFFFu));
        Set(FLsign, () => Ld(size == 1 ? 0x80u : 0x80000000u));
        Set(FLazy, () => Ld(AllArith));
    }

    /// <summary>Puts CF (0 or 1) into _pc: from the locals of the last producer if known, else from the CPU.</summary>
    void LoadCarry()
    {
        var il = _il;
        if (!_fastCarry[_cur])
        {
            il.Emit(OpCodes.Ldarg_0);
            CallHelper(MCarry);
        }
        else if (_prodKind == LAdd)
        {
            il.Emit(OpCodes.Ldloc, _pres);
            il.Emit(OpCodes.Ldloc, _pa);
            il.Emit(OpCodes.Clt_Un);
        }
        else if (_prodKind == LSub)
        {
            il.Emit(OpCodes.Ldloc, _pa);
            il.Emit(OpCodes.Ldloc, _pb);
            il.Emit(OpCodes.Clt_Un);
        }
        else if (_prodKind == LLogic)
        {
            Ld(0);
        }
        else if (_prodKind == KSzp)
        {
            il.Emit(OpCodes.Ldloc, _pc);
            Ld(FlagCF);
            il.Emit(OpCodes.And);
        }
        else
        {
            il.Emit(OpCodes.Ldloc, _pc); // KInc/KDec: already 0/1
        }

        il.Emit(OpCodes.Stloc, _pc);
    }

    /// <summary>Records the flags of the producer just computed into the locals (or leaves them pending).</summary>
    void Produced(int kind, int size)
    {
        if (_liveAfter[_cur])
        {
            Record(kind, size, false);
            _pending = null;
        }
        else
        {
            _pending = (kind, size, false);
        }

        _prodKind = kind;
        _prodSize = size;
    }

    /// <summary>INC/DEC of the value on the stack (size 1 or 4); leaves the result on the stack.</summary>
    void IncDec(bool inc, int size)
    {
        var il = _il;
        il.Emit(OpCodes.Stloc, _t0);
        LoadCarry(); // reads the previous producer's locals: before _pa is overwritten
        il.Emit(OpCodes.Ldloc, _t0);
        il.Emit(OpCodes.Stloc, _pa);
        il.Emit(OpCodes.Ldloc, _pa);
        Ld(1);
        il.Emit(inc ? OpCodes.Add : OpCodes.Sub);
        if (size == 1)
        {
            Ld(0xFF);
            il.Emit(OpCodes.And);
        }
        il.Emit(OpCodes.Stloc, _pres);
        Produced(inc ? KInc : KDec, size);
        il.Emit(OpCodes.Ldloc, _pres);
    }

    /// <summary>SHL/SHR/SAR (op 4..7) by a constant count of the value on the stack; leaves the result on the stack.</summary>
    void ShiftConst(int op, int count, int size)
    {
        var il = _il;
        int bits = size * 8;
        uint m = size == 1 ? 0xFFu : 0xFFFFFFFFu, sb = size == 1 ? 0x80u : 0x80000000u;
        il.Emit(OpCodes.Stloc, _pa);
        if (op is 4 or 6) // SHL: CF = last bit out, OF = MSB(result) ^ CF
        {
            il.Emit(OpCodes.Ldloc, _pa);
            Ld(count);
            il.Emit(OpCodes.Shl);
            if (size == 1)
            {
                Ld(m);
                il.Emit(OpCodes.And);
            }
            il.Emit(OpCodes.Stloc, _pres);
            il.Emit(OpCodes.Ldloc, _pa);
            Ld(bits - count);
            il.Emit(OpCodes.Shr_Un);
            Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, _t1);
            il.Emit(OpCodes.Ldloc, _pres);
            Ld(bits - 1);
            il.Emit(OpCodes.Shr_Un);
            il.Emit(OpCodes.Ldloc, _t1);
            il.Emit(OpCodes.Xor);
        }
        else if (op == 5) // SHR: OF = MSB(operand)
        {
            il.Emit(OpCodes.Ldloc, _pa);
            Ld(count);
            il.Emit(OpCodes.Shr_Un);
            il.Emit(OpCodes.Stloc, _pres);
            il.Emit(OpCodes.Ldloc, _pa);
            Ld(count - 1);
            il.Emit(OpCodes.Shr_Un);
            Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, _t1);
            il.Emit(OpCodes.Ldloc, _pa);
            Ld(bits - 1);
            il.Emit(OpCodes.Shr_Un);
        }
        else // SAR: OF = 0
        {
            void Signed()
            {
                il.Emit(OpCodes.Ldloc, _pa);
                if (size == 1)
                {
                    il.Emit(OpCodes.Conv_I1);
                }
            }
            Signed();
            Ld(count);
            il.Emit(OpCodes.Shr);
            if (size == 1)
            {
                Ld(m);
                il.Emit(OpCodes.And);
            }
            il.Emit(OpCodes.Stloc, _pres);
            Signed();
            Ld(count - 1);
            il.Emit(OpCodes.Shr);
            Ld(1);
            il.Emit(OpCodes.And);
            il.Emit(OpCodes.Stloc, _t1);
            Ld(0);
        }
        // stack: OF (0/1); _t1: CF (0/1)  ->  _pc = CF | OF << 11
        Ld(11);
        il.Emit(OpCodes.Shl);
        il.Emit(OpCodes.Ldloc, _t1);
        il.Emit(OpCodes.Or);
        il.Emit(OpCodes.Stloc, _pc);
        _ = sb;
        Produced(KSzp, size);
        il.Emit(OpCodes.Ldloc, _pres);
    }

    /// <summary>32-bit IMUL of the two values on the stack; leaves the low half on the stack (CF = OF = overflow).</summary>
    void IMul32()
    {
        var il = _il;
        il.Emit(OpCodes.Stloc, _t1);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Ldloc, _t1);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Stloc, _l);
        il.Emit(OpCodes.Ldloc, _l);
        il.Emit(OpCodes.Conv_U4);
        il.Emit(OpCodes.Stloc, _pres);
        // overflow if the product does not fit into 32 signed bits
        il.Emit(OpCodes.Ldloc, _l);
        il.Emit(OpCodes.Ldloc, _l);
        il.Emit(OpCodes.Conv_I4);
        il.Emit(OpCodes.Conv_I8);
        il.Emit(OpCodes.Ceq);
        Ld(0);
        il.Emit(OpCodes.Ceq);
        Ld(FlagCF | FlagOF);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Stloc, _pc);
        Produced(KSzp, 4);
        il.Emit(OpCodes.Ldloc, _pres);
    }

    /// <summary>Pushes 1 if condition cc (0..15, as in Jcc) holds.</summary>
    void Cond(int cc)
    {
        var il = _il;
        int c = cc >> 1;
        bool neg = (cc & 1) != 0;
        uint sign = _prodSize == 1 ? 0x80u : 0x80000000u;
        void Pa() => il.Emit(OpCodes.Ldloc, _pa);
        void Pb() => il.Emit(OpCodes.Ldloc, _pb);
        void ResZero()
        {
            il.Emit(OpCodes.Ldloc, _pres);
            Ld(0);
            il.Emit(OpCodes.Ceq);
        }
        void ResSign()
        {
            il.Emit(OpCodes.Ldloc, _pres);
            Ld(sign);
            il.Emit(OpCodes.And);
            Ld(0);
            il.Emit(OpCodes.Cgt_Un);
        }
        void Not()
        {
            Ld(0);
            il.Emit(OpCodes.Ceq);
        }
        void Signed(Action load)
        {
            load();
            if (_prodSize == 1)
            {
                il.Emit(OpCodes.Conv_I1);
            }
        }

        bool done = true;
        if (!_fastCond[_cur])
        {
            done = false;
        }
        else if (_prodKind == LSub)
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
        else if (_prodKind == LLogic)
        {
            switch (c)
            {
                case 0: case 1: Ld(0); break;
                case 2: case 3: ResZero(); break;
                case 4: case 6: ResSign(); break;
                case 7: ResZero(); ResSign(); il.Emit(OpCodes.Or); break;
                default: done = false; break;
            }
        }
        else if (_prodKind == KSzp)
        {
            void Pc(uint bit)
            {
                il.Emit(OpCodes.Ldloc, _pc);
                Ld(bit);
                il.Emit(OpCodes.And);
                Ld(0);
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
        else if (_prodKind is KInc or KDec)
        {
            switch (c)
            {
                case 1: il.Emit(OpCodes.Ldloc, _pc); break;
                case 2: ResZero(); break;
                case 4: ResSign(); break;
                default: done = false; break;
            }
        }
        else if (_prodKind == LAdd)
        {
            switch (c)
            {
                case 1: il.Emit(OpCodes.Ldloc, _pres); Pa(); il.Emit(OpCodes.Clt_Un); break;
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
            Ld(cc);
            CallHelper(MCond); // includes the negation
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
        var il = _il;
        if (flush)
        {
            Flush();
        }

        il.Emit(OpCodes.Ldarg_0);
        Ld(d.Addr);
        il.Emit(OpCodes.Call, MStep);
        if (end)
        {
            Return(i + 1);
            return;
        }
        var cont = il.DefineLabel();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, FEip);
        Ld(d.Next);
        il.Emit(OpCodes.Beq, cont);
        Return(i + 1); // unexpected jump: the interpreter already stored everything
        il.MarkLabel(cont);
        if (reload)
        {
            Reload();
        }

        _prodKind = -1;
        _pending = null;
    }

    /// <summary>Takes a branch to target (inside the block if possible).</summary>
    void Jump(uint target, int i)
    {
        var il = _il;
        if (_index.TryGetValue(target, out int k))
        {
            if (k <= i)
            {
                // Back edge: count the loop and return to the dispatcher now and then
                il.Emit(OpCodes.Ldloc, _executed);
                Ld(i - k + 1);
                il.Emit(OpCodes.Add);
                il.Emit(OpCodes.Stloc, _executed);
                var go = il.DefineLabel();
                il.Emit(OpCodes.Ldloc, _executed);
                Ld(LoopBudget);
                il.Emit(OpCodes.Blt, go);
                ExitConst(target, 0);
                il.MarkLabel(go);
            }
            il.Emit(OpCodes.Br, _labels[k]);
            return;
        }
        ExitConst(target, i + 1);
    }

    /// <summary>Emits a translated instruction; returns true if the linear path ends here.</summary>
    bool EmitNative(Insn d, int i)
    {
        var il = _il;
        bool live = _liveAfter[i];
        byte op = d.Op;
        if (IsXmmMove(d))
        {
            EmitXmmMove(d);
            return false;
        }

        if (op < 0x40 && op != 0x0F)
        {
            int alu = op >> 3, form = op & 7;
            int size = (form & 1) == 0 ? 1 : 4;
            if (alu is 2 or 3)
            {
                LoadCarry();
            }

            switch (form)
            {
                case 0:
                case 1:
                    LoadE(d, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, _pres);
                        StoreE(d, size, reuseAddr: true);
                    }
                    return false;
                case 2:
                case 3:
                    LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    LoadE(d, size);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, _pres);
                        StReg(d.Reg, size);
                    }
                    return false;
                default: // 4: AL, imm8; 5: EAX, imm32
                    LdReg(0, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    Ld(d.Imm);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(alu, size, live);
                    if (alu != 7)
                    {
                        il.Emit(OpCodes.Ldloc, _pres);
                        StReg(0, size);
                    }
                    return false;
            }
        }

        switch (op)
        {
            case >= 0x40 and <= 0x4F:
                {
                    int r = op & 7;
                    LdR(r);
                    IncDec(op < 0x48, 4);
                    StR(r);
                    return false;
                }
            case >= 0x50 and <= 0x57:
                LdR(op - 0x50); il.Emit(OpCodes.Stloc, _wv); PushWv(d.Addr); return false;
            case >= 0x58 and <= 0x5F:
                PopT0(d.Addr); il.Emit(OpCodes.Ldloc, _t0); StR(op - 0x58); return false;
            case 0x68: Ld(d.Imm); il.Emit(OpCodes.Stloc, _wv); PushWv(d.Addr); return false;
            case 0x6A: Ld((uint)(sbyte)d.Imm); il.Emit(OpCodes.Stloc, _wv); PushWv(d.Addr); return false;
            case 0x69:
            case 0x6B:
                LoadE(d, 4);
                Ld(op == 0x6B ? (uint)(sbyte)d.Imm : d.Imm);
                IMul32();
                StR(d.Reg);
                return false;
            case >= 0x70 and <= 0x7F:
                return EmitJcc(d, i, op - 0x70);
            case 0x80:
            case 0x81:
            case 0x83:
                {
                    int size = op == 0x80 ? 1 : 4;
                    if (d.Reg is 2 or 3)
                    {
                        LoadCarry();
                    }

                    LoadE(d, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    Ld(op == 0x83 ? (uint)(sbyte)d.Imm : d.Imm);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(d.Reg, size, live);
                    if (d.Reg != 7)
                    {
                        il.Emit(OpCodes.Ldloc, _pres);
                        StoreE(d, size, reuseAddr: true);
                    }
                    return false;
                }
            case 0x84:
            case 0x85:
                {
                    int size = op == 0x84 ? 1 : 4;
                    LoadE(d, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    LdReg(d.Reg, size);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(4, size, live);
                    return false;
                }
            case 0xA8:
            case 0xA9:
                {
                    int size = op == 0xA8 ? 1 : 4;
                    LdReg(0, size);
                    il.Emit(OpCodes.Stloc, _pa);
                    Ld(d.Imm);
                    il.Emit(OpCodes.Stloc, _pb);
                    Alu(4, size, live);
                    return false;
                }
            case 0x87: // XCHG reg, reg
                LdR(d.Rm);
                il.Emit(OpCodes.Stloc, _t0);
                LdR(d.Reg);
                StR(d.Rm);
                il.Emit(OpCodes.Ldloc, _t0);
                StR(d.Reg);
                return false;
            case 0x88: LdR8(d.Reg); StoreE(d, 1); return false;
            case 0x89: LdR(d.Reg); StoreE(d, 4); return false;
            case 0x8A: LoadE(d, 1); StR8(d.Reg); return false;
            case 0x8B: LoadE(d, 4); StR(d.Reg); return false;
            case 0x8D: EA(d, segment: false); StR(d.Reg); return false;
            case 0x8F: // POP r/m32 (the address uses the incremented ESP)
                PopT0(d.Addr); il.Emit(OpCodes.Ldloc, _t0); StoreE(d, 4); return false;
            case 0x90: return false;
            case >= 0x91 and <= 0x97:
                {
                    int r = op - 0x90;
                    LdR(r);
                    il.Emit(OpCodes.Stloc, _t0);
                    LdR(0);
                    StR(r);
                    il.Emit(OpCodes.Ldloc, _t0);
                    StR(0);
                    return false;
                }
            case 0x98: LdR(0); il.Emit(OpCodes.Conv_I2); StR(0); return false;                         // CWDE
            case 0x99: LdR(0); Ld(31); il.Emit(OpCodes.Shr); StR(2); return false;                     // CDQ
            case 0xA0:
            case 0xA1:
                {
                    int size = op == 0xA0 ? 1 : 4;
                    Ld(d.Imm);
                    Seg(d);
                    il.Emit(OpCodes.Stloc, _addr);
                    ReadMem(size, d.Addr);
                    StReg(0, size);
                    return false;
                }
            case 0xA2:
            case 0xA3:
                {
                    int size = op == 0xA2 ? 1 : 4;
                    LdReg(0, size);
                    il.Emit(OpCodes.Stloc, _wv);
                    Ld(d.Imm);
                    Seg(d);
                    il.Emit(OpCodes.Stloc, _addr);
                    WriteMem(size, d.Addr);
                    return false;
                }
            case >= 0xB0 and <= 0xB7: Ld(d.Imm); StR8(op - 0xB0); return false;
            case >= 0xB8 and <= 0xBF: Ld(d.Imm); StR(op - 0xB8); return false;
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
                        LoadE(d, size);
                        ShiftConst(d.Reg, count, size);
                        StoreE(d, size, reuseAddr: true);
                        return false;
                    }
                    LoadE(d, size);
                    il.Emit(OpCodes.Stloc, _t0);
                    il.Emit(OpCodes.Ldarg_0);
                    Ld(d.Reg);
                    il.Emit(OpCodes.Ldloc, _t0);
                    if (op <= 0xC1)
                    {
                        Ld(d.Imm);
                    }
                    else if (op <= 0xD1)
                    {
                        Ld(1);
                    }
                    else
                    {
                        LdR(1);
                        Ld(0xFF);
                        il.Emit(OpCodes.And);
                    }
                    Ld(size);
                    CallHelper(MShift);
                    StoreE(d, size, reuseAddr: true);
                    _prodKind = -1;
                    return false;
                }
            case 0xC2:
            case 0xC3:
                PopT0(d.Addr, op == 0xC2 ? d.Imm : 0);
                ExitLocal(_t0, i + 1);
                return true;
            case 0xC6: Ld(d.Imm); StoreE(d, 1); return false;
            case 0xC7: Ld(d.Imm); StoreE(d, 4); return false;
            case 0xC9: // LEAVE
                LdR(5);
                StR(4);
                PopT0(d.Addr);
                il.Emit(OpCodes.Ldloc, _t0);
                StR(5);
                return false;
            case 0xE8:
                Ld(d.Next);
                il.Emit(OpCodes.Stloc, _wv);
                PushWv(d.Addr);
                ExitConst(BranchTarget(d), i + 1);
                return true;
            case 0xE9:
            case 0xEB:
                Jump(BranchTarget(d), i);
                return true;
            case 0xF6:
            case 0xF7:
                {
                    int size = op == 0xF6 ? 1 : 4;
                    switch (d.Reg)
                    {
                        case 0:
                        case 1: // TEST r/m, imm
                            LoadE(d, size);
                            il.Emit(OpCodes.Stloc, _pa);
                            Ld(d.Imm);
                            il.Emit(OpCodes.Stloc, _pb);
                            Alu(4, size, live);
                            return false;
                        case 2: // NOT
                            LoadE(d, size);
                            il.Emit(OpCodes.Not);
                            StoreE(d, size, reuseAddr: true);
                            return false;
                        default: // 3: NEG = 0 - v (CF = v != 0, as SUB computes it)
                            LoadE(d, size);
                            il.Emit(OpCodes.Stloc, _pb);
                            Ld(0);
                            il.Emit(OpCodes.Stloc, _pa);
                            Alu(5, size, live);
                            il.Emit(OpCodes.Ldloc, _pres);
                            StoreE(d, size, reuseAddr: true);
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
                            LoadE(d, size);
                            IncDec(d.Reg == 0, size);
                            StoreE(d, size, reuseAddr: true);
                            return false;
                        case 2: // CALL r/m32
                            LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, _t1);
                            Ld(d.Next);
                            il.Emit(OpCodes.Stloc, _wv);
                            PushWv(d.Addr);
                            ExitLocal(_t1, i + 1);
                            return true;
                        case 4: // JMP r/m32
                            LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, _t1);
                            ExitLocal(_t1, i + 1);
                            return true;
                        default: // 6: PUSH r/m32
                            LoadE(d, 4);
                            il.Emit(OpCodes.Stloc, _wv);
                            PushWv(d.Addr);
                            return false;
                    }
                }
            case 0x0F:
                {
                    byte op2 = d.Op2;
                    switch (op2)
                    {
                        case >= 0x80 and <= 0x8F:
                            return EmitJcc(d, i, op2 - 0x80);
                        case >= 0x90 and <= 0x9F:
                            Cond(op2 - 0x90);
                            StoreE(d, 1);
                            return false;
                        case >= 0x40 and <= 0x4F:
                            {
                                LoadE(d, 4);
                                il.Emit(OpCodes.Stloc, _t0);
                                var skip = il.DefineLabel();
                                Cond(op2 - 0x40);
                                il.Emit(OpCodes.Brfalse, skip);
                                il.Emit(OpCodes.Ldloc, _t0);
                                StR(d.Reg);
                                il.MarkLabel(skip);
                                return false;
                            }
                        case 0xB6: LoadE(d, 1); StR(d.Reg); return false;
                        case 0xB7: LoadE(d, 2); StR(d.Reg); return false;
                        case 0xBE: LoadE(d, 1); il.Emit(OpCodes.Conv_I1); StR(d.Reg); return false;
                        case 0xBF: LoadE(d, 2); il.Emit(OpCodes.Conv_I2); StR(d.Reg); return false;
                        case 0xAF:
                            LoadE(d, 4);
                            LdR(d.Reg);
                            IMul32();
                            StR(d.Reg);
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
        _il.Emit(OpCodes.Ldarg_0);
        _il.Emit(OpCodes.Ldfld, FXmm);
        Ld(r * 16);
        _il.Emit(OpCodes.Ldelema, typeof(byte));
    }

    void EmitXmmMove(Insn d)
    {
        var il = _il;
        bool load = d.Op2 is 0x6F or 0x28 or 0x10;
        int xr = d.Reg;
        if (d.IsRegOperand)
        {
            il.Emit(OpCodes.Ldarg_0);
            if (load)
            {
                Ld(xr);
                Ld(d.Rm);
            }
            else
            {
                Ld(d.Rm);
                Ld(xr);
            }
            CallHelper(MXmmMove);
            return;
        }
        EA(d);
        il.Emit(OpCodes.Stloc, _addr);
        var slow = il.DefineLabel();
        var done = il.DefineLabel();
        // fast path: all 16 bytes on one mapped page (written pages must not hold compiled code)
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(0xFFF);
        il.Emit(OpCodes.And);
        Ld(0xFF0);
        il.Emit(OpCodes.Bgt_Un, slow);
        LdPtr(_mem.PageTable);
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(12);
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
            Ld((int)Memory.PageMapped);
            il.Emit(OpCodes.Bne_Un, slow);
        }
        if (load)
        {
            LdXmmRef(xr);
            LdPtr(_mem.Base);
            il.Emit(OpCodes.Ldloc, _addr);
            il.Emit(OpCodes.Conv_U);
            il.Emit(OpCodes.Add);
        }
        else
        {
            LdPtr(_mem.Base);
            il.Emit(OpCodes.Ldloc, _addr);
            il.Emit(OpCodes.Conv_U);
            il.Emit(OpCodes.Add);
            LdXmmRef(xr);
        }
        Ld(16);
        il.Emit(OpCodes.Unaligned, (byte)1);
        il.Emit(OpCodes.Cpblk);
        il.Emit(OpCodes.Br, done);
        il.MarkLabel(slow);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, _addr);
        Ld(xr);
        Ld(d.Addr);
        if (load)
        {
            CallHelper(MXmmLoad);
        }
        else
        {
            CallHelper(MXmmStore);
            il.Emit(OpCodes.Brfalse, done);
            Ld(1);
            il.Emit(OpCodes.Stloc, _smc);
        }
        il.MarkLabel(done);
        if (!load)
        {
            _wrote = true;
        }
    }

    bool EmitJcc(Insn d, int i, int cc)
    {
        var il = _il;
        var notTaken = il.DefineLabel();
        Cond(cc);
        il.Emit(OpCodes.Brfalse, notTaken);
        Jump(BranchTarget(d), i);
        il.MarkLabel(notTaken);
        return false;
    }
}
