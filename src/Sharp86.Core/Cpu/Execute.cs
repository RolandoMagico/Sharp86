namespace Sharp86.Cpu;

public sealed partial class X86Cpu
{
    void Execute(byte op)
    {
        // Classic ALU instructions 00..3F
        if (op < 0x40)
        {
            int kind = op & 7;
            if (kind < 6)
            {
                int aluOp = op >> 3;
                uint a, b, res;
                switch (kind)
                {
                    case 0:
                        DecodeModRM();
                        a = ReadE(1);
                        b = GetReg(_reg, 1);
                        res = Alu(aluOp, a, b, 1);
                        if (aluOp != 7)
                        {
                            WriteE(1, res);
                        }
                        return;
                    case 1:
                        DecodeModRM();
                        a = ReadE(OS);
                        b = GetReg(_reg, OS);
                        res = Alu(aluOp, a, b, OS);
                        if (aluOp != 7)
                        {
                            WriteE(OS, res);
                        }
                        return;
                    case 2:
                        DecodeModRM();
                        a = GetReg(_reg, 1);
                        b = ReadE(1);
                        res = Alu(aluOp, a, b, 1);
                        if (aluOp != 7)
                        {
                            SetReg(_reg, 1, res);
                        }
                        return;
                    case 3:
                        DecodeModRM();
                        a = GetReg(_reg, OS);
                        b = ReadE(OS);
                        res = Alu(aluOp, a, b, OS);
                        if (aluOp != 7)
                        {
                            SetReg(_reg, OS, res);
                        }
                        return;
                    case 4:
                        b = Fetch8();
                        res = Alu(aluOp, R[EAX] & 0xFF, b, 1);
                        if (aluOp != 7)
                        {
                            SetReg(EAX, 1, res);
                        }
                        return;
                    default:
                        b = FetchImm(OS);
                        res = Alu(aluOp, R[EAX], b, OS);
                        if (aluOp != 7)
                        {
                            SetReg(EAX, OS, res);
                        }
                        return;
                }
            }
            switch (op)
            {
                case 0x06: case 0x0E: case 0x16: case 0x1E: PushOS(0x2B); return;   // push seg
                case 0x07: case 0x17: case 0x1F: PopOS(); return;                    // pop seg
                case 0x0F: Execute0F(); return;
                case 0x27: Daa(); return;
                case 0x2F: Das(); return;
                default: throw Illegal();
            }
        }

        switch (op)
        {
            case 0x40: case 0x41: case 0x42: case 0x43: case 0x44: case 0x45: case 0x46: case 0x47: SetReg(op - 0x40, OS, Inc(GetReg(op - 0x40, OS), OS)); return;
            case 0x48: case 0x49: case 0x4A: case 0x4B: case 0x4C: case 0x4D: case 0x4E: case 0x4F: SetReg(op - 0x48, OS, Dec(GetReg(op - 0x48, OS), OS)); return;
            case 0x50: case 0x51: case 0x52: case 0x53: case 0x54: case 0x55: case 0x56: case 0x57: PushOS(GetReg(op - 0x50, OS)); return;
            case 0x58:
            case 0x59:
            case 0x5A:
            case 0x5B:
            case 0x5C:
            case 0x5D:
            case 0x5E:
            case 0x5F:
                {
                    uint v = PopOS();
                    SetReg(op - 0x58, OS, v);
                    return;
                }
            case 0x60: // PUSHAD
                {
                    uint t = R[ESP];
                    for (int i = 0; i < 8; i++)
                    {
                        Push32(i == ESP ? t : R[i]);
                    }

                    return;
                }
            case 0x61: // POPAD
                {
                    for (int i = 7; i >= 0; i--)
                    {
                        uint v = Pop32();
                        if (i != ESP)
                        {
                            R[i] = v;
                        }
                    }
                    return;
                }
            case 0x68: PushOS(FetchImm(OS)); return;
            case 0x6A: PushOS((uint)(sbyte)Fetch8()); return;
            case 0x69:
            case 0x6B:
                {
                    DecodeModRM();
                    int s = OS;
                    int src = SignExtend(ReadE(s), s);
                    int imm = op == 0x6B ? (sbyte)Fetch8() : SignExtend(FetchImm(s), s);
                    SetReg(_reg, s, IMul2(src, imm, s));
                    return;
                }
            case 0x70:
            case 0x71:
            case 0x72:
            case 0x73:
            case 0x74:
            case 0x75:
            case 0x76:
            case 0x77:
            case 0x78:
            case 0x79:
            case 0x7A:
            case 0x7B:
            case 0x7C:
            case 0x7D:
            case 0x7E:
            case 0x7F:
                {
                    int d = (sbyte)Fetch8();
                    if (Cond(op - 0x70))
                    {
                        Eip = (uint)(Eip + d);
                    }

                    return;
                }
            case 0x80:
            case 0x82:
            case 0x81:
            case 0x83:
                {
                    DecodeModRM();
                    int s = op == 0x80 || op == 0x82 ? 1 : OS;
                    uint a = ReadE(s);
                    uint b = op == 0x83 ? (uint)(sbyte)Fetch8() : FetchImm(s);
                    uint r = Alu(_reg, a, b, s);
                    if (_reg != 7)
                    {
                        WriteE(s, r);
                    }

                    return;
                }
            case 0x84: DecodeModRM(); Logic(ReadE(1) & GetReg(_reg, 1), 1); return;
            case 0x85: DecodeModRM(); Logic(ReadE(OS) & GetReg(_reg, OS), OS); return;
            case 0x86:
                {
                    DecodeModRM();
                    uint a = ReadE(1);
                    WriteE(1, GetReg(_reg, 1));
                    SetReg(_reg, 1, a);
                    return;
                }
            case 0x87:
                {
                    DecodeModRM();
                    uint a = ReadE(OS);
                    WriteE(OS, GetReg(_reg, OS));
                    SetReg(_reg, OS, a);
                    return;
                }
            case 0x88: DecodeModRM(); WriteE(1, GetReg(_reg, 1)); return;
            case 0x89: DecodeModRM(); WriteE(OS, GetReg(_reg, OS)); return;
            case 0x8A: DecodeModRM(); SetReg(_reg, 1, ReadE(1)); return;
            case 0x8B: DecodeModRM(); SetReg(_reg, OS, ReadE(OS)); return;
            case 0x8C: DecodeModRM(); WriteE(_eIsReg ? OS : 2, _reg switch { 1 => 0x23u, 4 => 0x53u, _ => 0x2Bu }); return;
            case 0x8D: DecodeModRM(); RequireMem(); SetReg(_reg, OS, _ea - _seg); return;
            case 0x8E: DecodeModRM(); ReadE(2); return; // load segment register: ignored (flat model)
            case 0x8F:
                {
                    uint v = PopOS();
                    DecodeModRM();
                    WriteE(OS, v);
                    return;
                }
            case 0x90: return; // NOP / PAUSE
            case 0x91:
            case 0x92:
            case 0x93:
            case 0x94:
            case 0x95:
            case 0x96:
            case 0x97:
                {
                    int r = op - 0x90;
                    uint t = GetReg(r, OS);
                    SetReg(r, OS, GetReg(EAX, OS));
                    SetReg(EAX, OS, t);
                    return;
                }
            case 0x98:
                if (_opSize)
                {
                    SetReg(EAX, 2, (uint)(sbyte)R[EAX]);
                }
                else
                {
                    R[EAX] = (uint)(short)R[EAX];
                }
                return;
            case 0x99:
                if (_opSize)
                {
                    SetReg(EDX, 2, (R[EAX] & 0x8000) != 0 ? 0xFFFFu : 0);
                }
                else
                {
                    R[EDX] = (R[EAX] & 0x80000000) != 0 ? 0xFFFFFFFF : 0;
                }

                return;
            case 0x9B: return; // FWAIT
            case 0x9C: PushOS(Eflags & 0x00FCFFFF); return;
            case 0x9D:
                {
                    uint v = PopOS();
                    Eflags = _opSize ? (Eflags & 0xFFFF0000) | v : v;
                    return;
                }
            case 0x9E:
                {
                    uint ah = (R[EAX] >> 8) & 0xFF;
                    Eflags = (Eflags & 0xFFFFFF00) | (ah & 0xD5) | 2;
                    return;
                }
            case 0x9F: SetReg(4, 1, Eflags & 0xD7); return; // AH = flags
            case 0xA0: SetReg(EAX, 1, Mem.Read8(Fetch32() + _seg)); return;
            case 0xA1: SetReg(EAX, OS, ReadMem(Fetch32() + _seg, OS)); return;
            case 0xA2: Mem.Write8(Fetch32() + _seg, (byte)R[EAX]); return;
            case 0xA3: WriteMem(Fetch32() + _seg, OS, R[EAX]); return;
            case 0xA4: StringOp(0, 1); return;
            case 0xA5: StringOp(0, OS); return;
            case 0xA6: StringOp(1, 1); return;
            case 0xA7: StringOp(1, OS); return;
            case 0xA8: Logic((R[EAX] & 0xFF) & Fetch8(), 1); return;
            case 0xA9: Logic(GetReg(EAX, OS) & FetchImm(OS), OS); return;
            case 0xAA: StringOp(2, 1); return;
            case 0xAB: StringOp(2, OS); return;
            case 0xAC: StringOp(3, 1); return;
            case 0xAD: StringOp(3, OS); return;
            case 0xAE: StringOp(4, 1); return;
            case 0xAF: StringOp(4, OS); return;
            case 0xB0: case 0xB1: case 0xB2: case 0xB3: case 0xB4: case 0xB5: case 0xB6: case 0xB7: SetReg(op - 0xB0, 1, Fetch8()); return;
            case 0xB8: case 0xB9: case 0xBA: case 0xBB: case 0xBC: case 0xBD: case 0xBE: case 0xBF: SetReg(op - 0xB8, OS, FetchImm(OS)); return;
            case 0xC0:
            case 0xC1:
            case 0xD0:
            case 0xD1:
            case 0xD2:
            case 0xD3:
                {
                    DecodeModRM();
                    int s = (op & 1) == 0 ? 1 : OS;
                    uint v = ReadE(s);
                    int count = op <= 0xC1 ? Fetch8() : op <= 0xD1 ? 1 : (int)(R[ECX] & 0xFF);
                    WriteE(s, Shift(_reg, v, count, s));
                    return;
                }
            case 0xC2:
                {
                    ushort n = Fetch16();
                    Eip = Pop32();
                    R[ESP] += n;
                    return;
                }
            case 0xC3: Eip = Pop32(); return;
            case 0xC6: DecodeModRM(); WriteE(1, Fetch8()); return;
            case 0xC7: DecodeModRM(); WriteE(OS, FetchImm(OS)); return;
            case 0xC8: // ENTER
                {
                    ushort size = Fetch16();
                    int level = Fetch8() & 31;
                    Push32(R[EBP]);
                    uint frame = R[ESP];
                    for (int i = 1; i < level; i++)
                    {
                        R[EBP] -= 4;
                        Push32(Mem.Read32(R[EBP]));
                    }
                    if (level > 0)
                    {
                        Push32(frame);
                    }

                    R[EBP] = frame;
                    R[ESP] -= size;
                    return;
                }
            case 0xC9: R[ESP] = R[EBP]; R[EBP] = Pop32(); return;
            case 0xCC: Eip = InstrStart; throw new GuestException(GuestException.Breakpoint, $"INT3 at 0x{InstrStart:X8}");
            case 0xCD:
                {
                    byte n = Fetch8();
                    Eip = InstrStart;
                    if (n == 0x29)
                    {
                        throw new GuestException(0xC0000409, $"__fastfail (INT 29h) at 0x{InstrStart:X8}, Code {R[ECX]}");
                    }

                    if (n == 3)
                    {
                        throw new GuestException(GuestException.Breakpoint, $"INT3 at 0x{InstrStart:X8}");
                    }

                    throw new GuestException(GuestException.AccessViolation, $"INT {n:X2}h (direct system call) at 0x{InstrStart:X8} is not supported");
                }
            case 0xCE:
                if (OF)
                {
                    Eip = InstrStart;
                    throw new GuestException(GuestException.IntOverflow, "INTO");
                }
                return;
            case 0xD7: SetReg(EAX, 1, Mem.Read8(R[EBX] + (R[EAX] & 0xFF) + _seg)); return;
            case 0xD8: case 0xD9: case 0xDA: case 0xDB: case 0xDC: case 0xDD: case 0xDE: case 0xDF: ExecuteFpu(op); return;
            case 0xE0:
            case 0xE1:
            case 0xE2:
                {
                    int d = (sbyte)Fetch8();
                    R[ECX]--;
                    bool take = R[ECX] != 0 && (op == 0xE2 || (op == 0xE1 ? ZF : !ZF));
                    if (take)
                    {
                        Eip = (uint)(Eip + d);
                    }

                    return;
                }
            case 0xE3:
                {
                    int d = (sbyte)Fetch8();
                    if (R[ECX] == 0)
                    {
                        Eip = (uint)(Eip + d);
                    }

                    return;
                }
            case 0xE8:
                {
                    int d = (int)Fetch32();
                    Push32(Eip);
                    Eip = (uint)(Eip + d);
                    return;
                }
            case 0xE9:
                {
                    int d = (int)Fetch32();
                    Eip = (uint)(Eip + d);
                    return;
                }
            case 0xEB:
                {
                    int d = (sbyte)Fetch8();
                    Eip = (uint)(Eip + d);
                    return;
                }
            case 0xF4:
            case 0xFA:
            case 0xFB:
            case 0xE4:
            case 0xE5:
            case 0xE6:
            case 0xE7:
            case 0xEC:
            case 0xED:
            case 0xEE:
            case 0xEF:
                Eip = InstrStart;
                throw new GuestException(GuestException.PrivilegedInstruction, $"Privileged instruction {op:X2} at 0x{InstrStart:X8}");
            case 0xF5: CF = !CF; return;
            case 0xF6: case 0xF7: Group3(op == 0xF6 ? 1 : OS); return;
            case 0xF8: CF = false; return;
            case 0xF9: CF = true; return;
            case 0xFC: DF = false; return;
            case 0xFD: DF = true; return;
            case 0xFE:
                DecodeModRM();
                if (_reg == 0)
                {
                    WriteE(1, Inc(ReadE(1), 1));
                }
                else if (_reg == 1)
                {
                    WriteE(1, Dec(ReadE(1), 1));
                }
                else
                {
                    throw Illegal();
                }

                return;
            case 0xFF:
                {
                    DecodeModRM();
                    switch (_reg)
                    {
                        case 0: WriteE(OS, Inc(ReadE(OS), OS)); return;
                        case 1: WriteE(OS, Dec(ReadE(OS), OS)); return;
                        case 2:
                            {
                                uint t = ReadE(4);
                                Push32(Eip);
                                Eip = t;
                                return;
                            }
                        case 4: Eip = ReadE(4); return;
                        case 6: PushOS(ReadE(OS)); return;
                        default: throw Illegal("Far call/jmp");
                    }
                }
        }
        throw Illegal();
    }

    uint IMul2(int a, int b, int size)
    {
        long r = (long)a * b;
        uint res = (uint)r & Mask(size);
        bool fits = size == 4 ? r == (int)r : size == 2 ? r == (short)r : r == (sbyte)r;
        CF = OF = !fits;
        AF = false; // undefined on x86; cleared, as the recompiler does
        SetSZP(res, size);
        return res;
    }

    void Group3(int s)
    {
        DecodeModRM();
        uint v = ReadE(s);
        switch (_reg)
        {
            case 0: case 1: Logic(v & FetchImm(s), s); return;
            case 2: WriteE(s, ~v & Mask(s)); return;
            case 3:
                {
                    uint r = Sub(0, v, 0, s);
                    CF = (v & Mask(s)) != 0;
                    WriteE(s, r);
                    return;
                }
            case 4: // MUL
                if (s == 1)
                {
                    uint r = (R[EAX] & 0xFF) * v;
                    SetReg(EAX, 2, r);
                    CF = OF = (r & 0xFF00) != 0;
                    SetSZP(r, 1);
                }
                else if (s == 2)
                {
                    uint r = (R[EAX] & 0xFFFF) * v;
                    SetReg(EAX, 2, r);
                    SetReg(EDX, 2, r >> 16);
                    CF = OF = (r >> 16) != 0;
                    SetSZP(r, 2);
                }
                else
                {
                    ulong r = (ulong)R[EAX] * v;
                    R[EAX] = (uint)r;
                    R[EDX] = (uint)(r >> 32);
                    CF = OF = R[EDX] != 0;
                    SetSZP((uint)r, 4);
                }
                return;
            case 5: // IMUL
                if (s == 1)
                {
                    int r = (sbyte)R[EAX] * (sbyte)v;
                    SetReg(EAX, 2, (uint)r);
                    CF = OF = r != (sbyte)r;
                    SetSZP((uint)r, 1);
                }
                else if (s == 2)
                {
                    int r = (short)R[EAX] * (short)v;
                    SetReg(EAX, 2, (uint)r);
                    SetReg(EDX, 2, (uint)r >> 16);
                    CF = OF = r != (short)r;
                    SetSZP((uint)r, 2);
                }
                else
                {
                    long r = (long)(int)R[EAX] * (int)v;
                    R[EAX] = (uint)r;
                    R[EDX] = (uint)(r >> 32);
                    CF = OF = r != (int)r;
                    SetSZP((uint)r, 4);
                }
                return;
            case 6: // DIV
                {
                    if ((v & Mask(s)) == 0)
                    {
                        Eip = InstrStart;
                        throw new GuestException(GuestException.IntDivideByZero, $"Division by zero at 0x{InstrStart:X8}");
                    }
                    if (s == 1)
                    {
                        uint n = R[EAX] & 0xFFFF;
                        uint q = n / v;
                        if (q > 0xFF)
                        {
                            throw DivOverflow();
                        }

                        SetReg(EAX, 1, q);
                        SetReg(4, 1, n % v);
                    }
                    else if (s == 2)
                    {
                        uint n = ((R[EDX] & 0xFFFF) << 16) | (R[EAX] & 0xFFFF);
                        uint q = n / v;
                        if (q > 0xFFFF)
                        {
                            throw DivOverflow();
                        }

                        SetReg(EAX, 2, q);
                        SetReg(EDX, 2, n % v);
                    }
                    else
                    {
                        ulong n = ((ulong)R[EDX] << 32) | R[EAX];
                        ulong q = n / v;
                        if (q > 0xFFFFFFFF)
                        {
                            throw DivOverflow();
                        }

                        R[EAX] = (uint)q;
                        R[EDX] = (uint)(n % v);
                    }
                    return;
                }
            default: // IDIV
                {
                    if ((v & Mask(s)) == 0)
                    {
                        Eip = InstrStart;
                        throw new GuestException(GuestException.IntDivideByZero, $"Division by zero at 0x{InstrStart:X8}");
                    }
                    if (s == 1)
                    {
                        int n = (short)R[EAX];
                        int d = (sbyte)v;
                        int q = n / d;
                        if (q != (sbyte)q)
                        {
                            throw DivOverflow();
                        }

                        SetReg(EAX, 1, (uint)q);
                        SetReg(4, 1, (uint)(n % d));
                    }
                    else if (s == 2)
                    {
                        int n = (int)(((R[EDX] & 0xFFFF) << 16) | (R[EAX] & 0xFFFF));
                        int d = (short)v;
                        long q = (long)n / d;
                        if (q != (short)q)
                        {
                            throw DivOverflow();
                        }

                        SetReg(EAX, 2, (uint)q);
                        SetReg(EDX, 2, (uint)(n % d));
                    }
                    else
                    {
                        long n = (long)(((ulong)R[EDX] << 32) | R[EAX]);
                        long d = (int)v;
                        if (n == long.MinValue && d == -1)
                        {
                            throw DivOverflow();
                        }

                        long q = n / d;
                        if (q != (int)q)
                        {
                            throw DivOverflow();
                        }

                        R[EAX] = (uint)q;
                        R[EDX] = (uint)(n % d);
                    }
                    return;
                }
        }
    }

    GuestException DivOverflow()
    {
        Eip = InstrStart;
        return new GuestException(GuestException.IntOverflow, $"Division overflow at 0x{InstrStart:X8}");
    }

    /// <summary>0=MOVS 1=CMPS 2=STOS 3=LODS 4=SCAS, with REP/REPE/REPNE.</summary>
    void StringOp(int kind, int s)
    {
        int step = DF ? -s : s;
        bool rep = _rep != 0;
        if (rep && R[ECX] == 0)
        {
            return;
        }

        // Fast path for REP MOVSB/D and REP STOSB/D with DF clear (forward)
        if (rep && !DF && (kind == 0 || kind == 2))
        {
            uint count = R[ECX];
            uint bytes = count * (uint)s;
            if (kind == 2)
            {
                if (s == 1)
                {
                    Mem.Fill(R[EDI], (byte)R[EAX], bytes);
                }
                else
                {
                    for (uint i = 0; i < count; i++)
                    {
                        WriteMem(R[EDI] + i * (uint)s, s, R[EAX]);
                    }
                }
            }
            else
            {
                uint src = R[ESI] + _seg, dst = R[EDI];
                if (dst > src && dst < src + bytes) // overlapping: element by element like the CPU
                {
                    for (uint i = 0; i < count; i++)
                    {
                        WriteMem(dst + i * (uint)s, s, ReadMem(src + i * (uint)s, s));
                    }
                }
                else
                {
                    Mem.Copy(dst, src, bytes);
                }

                R[ESI] += bytes;
            }
            R[EDI] += bytes;
            R[ECX] = 0;
            return;
        }

        do
        {
            switch (kind)
            {
                case 0: WriteMem(R[EDI], s, ReadMem(R[ESI] + _seg, s)); R[ESI] += (uint)step; R[EDI] += (uint)step; break;
                case 1: Sub(ReadMem(R[ESI] + _seg, s), ReadMem(R[EDI], s), 0, s); R[ESI] += (uint)step; R[EDI] += (uint)step; break;
                case 2: WriteMem(R[EDI], s, R[EAX]); R[EDI] += (uint)step; break;
                case 3: SetReg(EAX, s, ReadMem(R[ESI] + _seg, s)); R[ESI] += (uint)step; break;
                default: Sub(GetReg(EAX, s), ReadMem(R[EDI], s), 0, s); R[EDI] += (uint)step; break;
            }
            if (!rep)
            {
                return;
            }

            R[ECX]--;
            if (R[ECX] == 0)
            {
                return;
            }

            if (kind == 1 || kind == 4)
            {
                if (_rep == 0xF3 && !ZF)
                {
                    return;
                }

                if (_rep == 0xF2 && ZF)
                {
                    return;
                }
            }
        }
        while (true);
    }

    void Daa()
    {
        uint al = R[EAX] & 0xFF;
        bool cf = CF;
        if ((al & 0xF) > 9 || AF)
        {
            al += 6;
            AF = true;
        }
        else
        {
            AF = false;
        }

        if ((R[EAX] & 0xFF) > 0x99 || cf)
        {
            al += 0x60;
            CF = true;
        }
        else
        {
            CF = false;
        }

        SetReg(EAX, 1, al);
        SetSZP(al, 1);
    }

    void Das()
    {
        uint old = R[EAX] & 0xFF, al = old;
        bool cf = CF;
        if ((al & 0xF) > 9 || AF)
        {
            al -= 6;
            AF = true;
        }
        else
        {
            AF = false;
        }

        if (old > 0x99 || cf)
        {
            al -= 0x60;
            CF = true;
        }
        else
        {
            CF = false;
        }

        SetReg(EAX, 1, al);
        SetSZP(al, 1);
    }
}
