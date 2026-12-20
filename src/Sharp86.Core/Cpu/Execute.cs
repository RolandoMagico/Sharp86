namespace Sharp86.Cpu;

public sealed partial class X86Cpu
{
    private void Execute(byte op)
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
                        this.DecodeModRM();
                        a = this.ReadE(1);
                        b = this.GetReg(this.reg, 1);
                        res = this.Alu(aluOp, a, b, 1);
                        if (aluOp != 7)
                        {
                            this.WriteE(1, res);
                        }

                        return;
                    case 1:
                        this.DecodeModRM();
                        a = this.ReadE(this.OS);
                        b = this.GetReg(this.reg, this.OS);
                        res = this.Alu(aluOp, a, b, this.OS);
                        if (aluOp != 7)
                        {
                            this.WriteE(this.OS, res);
                        }

                        return;
                    case 2:
                        this.DecodeModRM();
                        a = this.GetReg(this.reg, 1);
                        b = this.ReadE(1);
                        res = this.Alu(aluOp, a, b, 1);
                        if (aluOp != 7)
                        {
                            this.SetReg(this.reg, 1, res);
                        }

                        return;
                    case 3:
                        this.DecodeModRM();
                        a = this.GetReg(this.reg, this.OS);
                        b = this.ReadE(this.OS);
                        res = this.Alu(aluOp, a, b, this.OS);
                        if (aluOp != 7)
                        {
                            this.SetReg(this.reg, this.OS, res);
                        }

                        return;
                    case 4:
                        b = this.Fetch8();
                        res = this.Alu(aluOp, this.R[EAX] & 0xFF, b, 1);
                        if (aluOp != 7)
                        {
                            this.SetReg(EAX, 1, res);
                        }

                        return;
                    default:
                        b = this.FetchImm(this.OS);
                        res = this.Alu(aluOp, this.R[EAX], b, this.OS);
                        if (aluOp != 7)
                        {
                            this.SetReg(EAX, this.OS, res);
                        }

                        return;
                }
            }

            switch (op)
            {
                case 0x06: case 0x0E: case 0x16: case 0x1E: this.PushOS(0x2B); return;   // push seg
                case 0x07: case 0x17: case 0x1F: this.PopOS(); return;                    // pop seg
                case 0x0F: this.Execute0F(); return;
                case 0x27: this.Daa(); return;
                case 0x2F: this.Das(); return;
                default: throw this.Illegal();
            }
        }

        switch (op)
        {
            case 0x40: case 0x41: case 0x42: case 0x43: case 0x44: case 0x45: case 0x46: case 0x47: this.SetReg(op - 0x40, this.OS, this.Inc(this.GetReg(op - 0x40, this.OS), this.OS)); return;
            case 0x48: case 0x49: case 0x4A: case 0x4B: case 0x4C: case 0x4D: case 0x4E: case 0x4F: this.SetReg(op - 0x48, this.OS, this.Dec(this.GetReg(op - 0x48, this.OS), this.OS)); return;
            case 0x50: case 0x51: case 0x52: case 0x53: case 0x54: case 0x55: case 0x56: case 0x57: this.PushOS(this.GetReg(op - 0x50, this.OS)); return;
            case 0x58:
            case 0x59:
            case 0x5A:
            case 0x5B:
            case 0x5C:
            case 0x5D:
            case 0x5E:
            case 0x5F:
                {
                    uint v = this.PopOS();
                    this.SetReg(op - 0x58, this.OS, v);
                    return;
                }

            case 0x60: // PUSHAD
                {
                    uint t = this.R[ESP];
                    for (int i = 0; i < 8; i++)
                    {
                        this.Push32(i == ESP ? t : this.R[i]);
                    }

                    return;
                }

            case 0x61: // POPAD
                {
                    for (int i = 7; i >= 0; i--)
                    {
                        uint v = this.Pop32();
                        if (i != ESP)
                        {
                            this.R[i] = v;
                        }
                    }

                    return;
                }

            case 0x68: this.PushOS(this.FetchImm(this.OS)); return;
            case 0x6A: this.PushOS((uint)(sbyte)this.Fetch8()); return;
            case 0x69:
            case 0x6B:
                {
                    this.DecodeModRM();
                    int s = this.OS;
                    int src = SignExtend(this.ReadE(s), s);
                    int imm = op == 0x6B ? (sbyte)this.Fetch8() : SignExtend(this.FetchImm(s), s);
                    this.SetReg(this.reg, s, this.IMul2(src, imm, s));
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
                    int d = (sbyte)this.Fetch8();
                    if (this.Cond(op - 0x70))
                    {
                        this.Eip = (uint)(this.Eip + d);
                    }

                    return;
                }

            case 0x80:
            case 0x82:
            case 0x81:
            case 0x83:
                {
                    this.DecodeModRM();
                    int s = op == 0x80 || op == 0x82 ? 1 : this.OS;
                    uint a = this.ReadE(s);
                    uint b = op == 0x83 ? (uint)(sbyte)this.Fetch8() : this.FetchImm(s);
                    uint r = this.Alu(this.reg, a, b, s);
                    if (this.reg != 7)
                    {
                        this.WriteE(s, r);
                    }

                    return;
                }

            case 0x84: this.DecodeModRM(); this.Logic(this.ReadE(1) & this.GetReg(this.reg, 1), 1); return;
            case 0x85: this.DecodeModRM(); this.Logic(this.ReadE(this.OS) & this.GetReg(this.reg, this.OS), this.OS); return;
            case 0x86:
                {
                    this.DecodeModRM();
                    uint a = this.ReadE(1);
                    this.WriteE(1, this.GetReg(this.reg, 1));
                    this.SetReg(this.reg, 1, a);
                    return;
                }

            case 0x87:
                {
                    this.DecodeModRM();
                    uint a = this.ReadE(this.OS);
                    this.WriteE(this.OS, this.GetReg(this.reg, this.OS));
                    this.SetReg(this.reg, this.OS, a);
                    return;
                }

            case 0x88: this.DecodeModRM(); this.WriteE(1, this.GetReg(this.reg, 1)); return;
            case 0x89: this.DecodeModRM(); this.WriteE(this.OS, this.GetReg(this.reg, this.OS)); return;
            case 0x8A: this.DecodeModRM(); this.SetReg(this.reg, 1, this.ReadE(1)); return;
            case 0x8B: this.DecodeModRM(); this.SetReg(this.reg, this.OS, this.ReadE(this.OS)); return;
            case 0x8C: this.DecodeModRM(); this.WriteE(this.eIsReg ? this.OS : 2, this.reg switch { 1 => 0x23u, 4 => 0x53u, _ => 0x2Bu }); return;
            case 0x8D: this.DecodeModRM(); this.RequireMem(); this.SetReg(this.reg, this.OS, this.ea - this.seg); return;
            case 0x8E: this.DecodeModRM(); this.ReadE(2); return; // load segment register: ignored (flat model)
            case 0x8F:
                {
                    uint v = this.PopOS();
                    this.DecodeModRM();
                    this.WriteE(this.OS, v);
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
                    uint t = this.GetReg(r, this.OS);
                    this.SetReg(r, this.OS, this.GetReg(EAX, this.OS));
                    this.SetReg(EAX, this.OS, t);
                    return;
                }

            case 0x98:
                if (this.opSize)
                {
                    this.SetReg(EAX, 2, (uint)(sbyte)this.R[EAX]);
                }
                else
                {
                    this.R[EAX] = (uint)(short)this.R[EAX];
                }

                return;
            case 0x99:
                if (this.opSize)
                {
                    this.SetReg(EDX, 2, (this.R[EAX] & 0x8000) != 0 ? 0xFFFFu : 0);
                }
                else
                {
                    this.R[EDX] = (this.R[EAX] & 0x80000000) != 0 ? 0xFFFFFFFF : 0;
                }

                return;
            case 0x9B: return; // FWAIT
            case 0x9C: this.PushOS(this.Eflags & 0x00FCFFFF); return;
            case 0x9D:
                {
                    uint v = this.PopOS();
                    this.Eflags = this.opSize ? (this.Eflags & 0xFFFF0000) | v : v;
                    return;
                }

            case 0x9E:
                {
                    uint ah = (this.R[EAX] >> 8) & 0xFF;
                    this.Eflags = (this.Eflags & 0xFFFFFF00) | (ah & 0xD5) | 2;
                    return;
                }

            case 0x9F: this.SetReg(4, 1, this.Eflags & 0xD7); return; // AH = flags
            case 0xA0: this.SetReg(EAX, 1, this.Mem.Read8(this.Fetch32() + this.seg)); return;
            case 0xA1: this.SetReg(EAX, this.OS, this.ReadMem(this.Fetch32() + this.seg, this.OS)); return;
            case 0xA2: this.Mem.Write8(this.Fetch32() + this.seg, (byte)this.R[EAX]); return;
            case 0xA3: this.WriteMem(this.Fetch32() + this.seg, this.OS, this.R[EAX]); return;
            case 0xA4: this.StringOp(0, 1); return;
            case 0xA5: this.StringOp(0, this.OS); return;
            case 0xA6: this.StringOp(1, 1); return;
            case 0xA7: this.StringOp(1, this.OS); return;
            case 0xA8: this.Logic((this.R[EAX] & 0xFF) & this.Fetch8(), 1); return;
            case 0xA9: this.Logic(this.GetReg(EAX, this.OS) & this.FetchImm(this.OS), this.OS); return;
            case 0xAA: this.StringOp(2, 1); return;
            case 0xAB: this.StringOp(2, this.OS); return;
            case 0xAC: this.StringOp(3, 1); return;
            case 0xAD: this.StringOp(3, this.OS); return;
            case 0xAE: this.StringOp(4, 1); return;
            case 0xAF: this.StringOp(4, this.OS); return;
            case 0xB0: case 0xB1: case 0xB2: case 0xB3: case 0xB4: case 0xB5: case 0xB6: case 0xB7: this.SetReg(op - 0xB0, 1, this.Fetch8()); return;
            case 0xB8: case 0xB9: case 0xBA: case 0xBB: case 0xBC: case 0xBD: case 0xBE: case 0xBF: this.SetReg(op - 0xB8, this.OS, this.FetchImm(this.OS)); return;
            case 0xC0:
            case 0xC1:
            case 0xD0:
            case 0xD1:
            case 0xD2:
            case 0xD3:
                {
                    this.DecodeModRM();
                    int s = (op & 1) == 0 ? 1 : this.OS;
                    uint v = this.ReadE(s);
                    int count = op <= 0xC1 ? this.Fetch8() : op <= 0xD1 ? 1 : (int)(this.R[ECX] & 0xFF);
                    this.WriteE(s, this.Shift(this.reg, v, count, s));
                    return;
                }

            case 0xC2:
                {
                    ushort n = this.Fetch16();
                    this.Eip = this.Pop32();
                    this.R[ESP] += n;
                    return;
                }

            case 0xC3: this.Eip = this.Pop32(); return;
            case 0xC6: this.DecodeModRM(); this.WriteE(1, this.Fetch8()); return;
            case 0xC7: this.DecodeModRM(); this.WriteE(this.OS, this.FetchImm(this.OS)); return;
            case 0xC8: // ENTER
                {
                    ushort size = this.Fetch16();
                    int level = this.Fetch8() & 31;
                    this.Push32(this.R[EBP]);
                    uint frame = this.R[ESP];
                    for (int i = 1; i < level; i++)
                    {
                        this.R[EBP] -= 4;
                        this.Push32(this.Mem.Read32(this.R[EBP]));
                    }

                    if (level > 0)
                    {
                        this.Push32(frame);
                    }

                    this.R[EBP] = frame;
                    this.R[ESP] -= size;
                    return;
                }

            case 0xC9: this.R[ESP] = this.R[EBP]; this.R[EBP] = this.Pop32(); return;
            case 0xCC: this.Eip = this.InstrStart; throw new GuestException(GuestException.Breakpoint, $"INT3 at 0x{this.InstrStart:X8}");
            case 0xCD:
                {
                    byte n = this.Fetch8();
                    this.Eip = this.InstrStart;
                    if (n == 0x29)
                    {
                        throw new GuestException(0xC0000409, $"__fastfail (INT 29h) at 0x{this.InstrStart:X8}, Code {this.R[ECX]}");
                    }

                    if (n == 3)
                    {
                        throw new GuestException(GuestException.Breakpoint, $"INT3 at 0x{this.InstrStart:X8}");
                    }

                    throw new GuestException(GuestException.AccessViolation, $"INT {n:X2}h (direct system call) at 0x{this.InstrStart:X8} is not supported");
                }

            case 0xCE:
                if (this.OF)
                {
                    this.Eip = this.InstrStart;
                    throw new GuestException(GuestException.IntOverflow, "INTO");
                }

                return;
            case 0xD7: this.SetReg(EAX, 1, this.Mem.Read8(this.R[EBX] + (this.R[EAX] & 0xFF) + this.seg)); return;
            case 0xD8: case 0xD9: case 0xDA: case 0xDB: case 0xDC: case 0xDD: case 0xDE: case 0xDF: this.ExecuteFpu(op); return;
            case 0xE0:
            case 0xE1:
            case 0xE2:
                {
                    int d = (sbyte)this.Fetch8();
                    this.R[ECX]--;
                    bool take = this.R[ECX] != 0 && (op == 0xE2 || (op == 0xE1 ? this.ZF : !this.ZF));
                    if (take)
                    {
                        this.Eip = (uint)(this.Eip + d);
                    }

                    return;
                }

            case 0xE3:
                {
                    int d = (sbyte)this.Fetch8();
                    if (this.R[ECX] == 0)
                    {
                        this.Eip = (uint)(this.Eip + d);
                    }

                    return;
                }

            case 0xE8:
                {
                    int d = (int)this.Fetch32();
                    this.Push32(this.Eip);
                    this.Eip = (uint)(this.Eip + d);
                    return;
                }

            case 0xE9:
                {
                    int d = (int)this.Fetch32();
                    this.Eip = (uint)(this.Eip + d);
                    return;
                }

            case 0xEB:
                {
                    int d = (sbyte)this.Fetch8();
                    this.Eip = (uint)(this.Eip + d);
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
                this.Eip = this.InstrStart;
                throw new GuestException(GuestException.PrivilegedInstruction, $"Privileged instruction {op:X2} at 0x{this.InstrStart:X8}");
            case 0xF5: this.CF = !this.CF; return;
            case 0xF6: case 0xF7: this.Group3(op == 0xF6 ? 1 : this.OS); return;
            case 0xF8: this.CF = false; return;
            case 0xF9: this.CF = true; return;
            case 0xFC: this.DF = false; return;
            case 0xFD: this.DF = true; return;
            case 0xFE:
                this.DecodeModRM();
                if (this.reg == 0)
                {
                    this.WriteE(1, this.Inc(this.ReadE(1), 1));
                }
                else if (this.reg == 1)
                {
                    this.WriteE(1, this.Dec(this.ReadE(1), 1));
                }
                else
                {
                    throw this.Illegal();
                }

                return;
            case 0xFF:
                {
                    this.DecodeModRM();
                    switch (this.reg)
                    {
                        case 0: this.WriteE(this.OS, this.Inc(this.ReadE(this.OS), this.OS)); return;
                        case 1: this.WriteE(this.OS, this.Dec(this.ReadE(this.OS), this.OS)); return;
                        case 2:
                            {
                                uint t = this.ReadE(4);
                                this.Push32(this.Eip);
                                this.Eip = t;
                                return;
                            }

                        case 4: this.Eip = this.ReadE(4); return;
                        case 6: this.PushOS(this.ReadE(this.OS)); return;
                        default: throw this.Illegal("Far call/jmp");
                    }
                }
        }

        throw this.Illegal();
    }

    private uint IMul2(int a, int b, int size)
    {
        long r = (long)a * b;
        uint res = (uint)r & Mask(size);
        bool fits = size == 4 ? r == (int)r : size == 2 ? r == (short)r : r == (sbyte)r;
        this.CF = this.OF = !fits;
        this.AF = false; // undefined on x86; cleared, as the recompiler does
        this.SetSZP(res, size);
        return res;
    }

    private void Group3(int s)
    {
        this.DecodeModRM();
        uint v = this.ReadE(s);
        switch (this.reg)
        {
            case 0: case 1: this.Logic(v & this.FetchImm(s), s); return;
            case 2: this.WriteE(s, ~v & Mask(s)); return;
            case 3:
                {
                    uint r = this.Sub(0, v, 0, s);
                    this.CF = (v & Mask(s)) != 0;
                    this.WriteE(s, r);
                    return;
                }

            case 4: // MUL
                if (s == 1)
                {
                    uint r = (this.R[EAX] & 0xFF) * v;
                    this.SetReg(EAX, 2, r);
                    this.CF = this.OF = (r & 0xFF00) != 0;
                    this.SetSZP(r, 1);
                }
                else if (s == 2)
                {
                    uint r = (this.R[EAX] & 0xFFFF) * v;
                    this.SetReg(EAX, 2, r);
                    this.SetReg(EDX, 2, r >> 16);
                    this.CF = this.OF = (r >> 16) != 0;
                    this.SetSZP(r, 2);
                }
                else
                {
                    ulong r = (ulong)this.R[EAX] * v;
                    this.R[EAX] = (uint)r;
                    this.R[EDX] = (uint)(r >> 32);
                    this.CF = this.OF = this.R[EDX] != 0;
                    this.SetSZP((uint)r, 4);
                }

                return;
            case 5: // IMUL
                if (s == 1)
                {
                    int r = (sbyte)this.R[EAX] * (sbyte)v;
                    this.SetReg(EAX, 2, (uint)r);
                    this.CF = this.OF = r != (sbyte)r;
                    this.SetSZP((uint)r, 1);
                }
                else if (s == 2)
                {
                    int r = (short)this.R[EAX] * (short)v;
                    this.SetReg(EAX, 2, (uint)r);
                    this.SetReg(EDX, 2, (uint)r >> 16);
                    this.CF = this.OF = r != (short)r;
                    this.SetSZP((uint)r, 2);
                }
                else
                {
                    long r = (long)(int)this.R[EAX] * (int)v;
                    this.R[EAX] = (uint)r;
                    this.R[EDX] = (uint)(r >> 32);
                    this.CF = this.OF = r != (int)r;
                    this.SetSZP((uint)r, 4);
                }

                return;
            case 6: // DIV
                {
                    if ((v & Mask(s)) == 0)
                    {
                        this.Eip = this.InstrStart;
                        throw new GuestException(GuestException.IntDivideByZero, $"Division by zero at 0x{this.InstrStart:X8}");
                    }

                    if (s == 1)
                    {
                        uint n = this.R[EAX] & 0xFFFF;
                        uint q = n / v;
                        if (q > 0xFF)
                        {
                            throw this.DivOverflow();
                        }

                        this.SetReg(EAX, 1, q);
                        this.SetReg(4, 1, n % v);
                    }
                    else if (s == 2)
                    {
                        uint n = ((this.R[EDX] & 0xFFFF) << 16) | (this.R[EAX] & 0xFFFF);
                        uint q = n / v;
                        if (q > 0xFFFF)
                        {
                            throw this.DivOverflow();
                        }

                        this.SetReg(EAX, 2, q);
                        this.SetReg(EDX, 2, n % v);
                    }
                    else
                    {
                        ulong n = ((ulong)this.R[EDX] << 32) | this.R[EAX];
                        ulong q = n / v;
                        if (q > 0xFFFFFFFF)
                        {
                            throw this.DivOverflow();
                        }

                        this.R[EAX] = (uint)q;
                        this.R[EDX] = (uint)(n % v);
                    }

                    return;
                }

            default: // IDIV
                {
                    if ((v & Mask(s)) == 0)
                    {
                        this.Eip = this.InstrStart;
                        throw new GuestException(GuestException.IntDivideByZero, $"Division by zero at 0x{this.InstrStart:X8}");
                    }

                    if (s == 1)
                    {
                        int n = (short)this.R[EAX];
                        int d = (sbyte)v;
                        int q = n / d;
                        if (q != (sbyte)q)
                        {
                            throw this.DivOverflow();
                        }

                        this.SetReg(EAX, 1, (uint)q);
                        this.SetReg(4, 1, (uint)(n % d));
                    }
                    else if (s == 2)
                    {
                        int n = (int)(((this.R[EDX] & 0xFFFF) << 16) | (this.R[EAX] & 0xFFFF));
                        int d = (short)v;
                        long q = (long)n / d;
                        if (q != (short)q)
                        {
                            throw this.DivOverflow();
                        }

                        this.SetReg(EAX, 2, (uint)q);
                        this.SetReg(EDX, 2, (uint)(n % d));
                    }
                    else
                    {
                        long n = (long)(((ulong)this.R[EDX] << 32) | this.R[EAX]);
                        long d = (int)v;
                        if (n == long.MinValue && d == -1)
                        {
                            throw this.DivOverflow();
                        }

                        long q = n / d;
                        if (q != (int)q)
                        {
                            throw this.DivOverflow();
                        }

                        this.R[EAX] = (uint)q;
                        this.R[EDX] = (uint)(n % d);
                    }

                    return;
                }
        }
    }

    private GuestException DivOverflow()
    {
        this.Eip = this.InstrStart;
        return new GuestException(GuestException.IntOverflow, $"Division overflow at 0x{this.InstrStart:X8}");
    }

    /// <summary>0=MOVS 1=CMPS 2=STOS 3=LODS 4=SCAS, with REP/REPE/REPNE.</summary>
    private void StringOp(int kind, int s)
    {
        int step = this.DF ? -s : s;
        bool rep = this.rep != 0;
        if (rep && this.R[ECX] == 0)
        {
            return;
        }

        // Fast path for REP MOVSB/D and REP STOSB/D with DF clear (forward)
        if (rep && !this.DF && (kind == 0 || kind == 2))
        {
            uint count = this.R[ECX];
            uint bytes = count * (uint)s;
            if (kind == 2)
            {
                if (s == 1)
                {
                    this.Mem.Fill(this.R[EDI], (byte)this.R[EAX], bytes);
                }
                else
                {
                    for (uint i = 0; i < count; i++)
                    {
                        this.WriteMem(this.R[EDI] + (i * (uint)s), s, this.R[EAX]);
                    }
                }
            }
            else
            {
                uint src = this.R[ESI] + this.seg, dst = this.R[EDI];
                if (dst > src && dst < src + bytes)
                {
                    // overlapping: element by element like the CPU
                    for (uint i = 0; i < count; i++)
                    {
                        this.WriteMem(dst + (i * (uint)s), s, this.ReadMem(src + (i * (uint)s), s));
                    }
                }
                else
                {
                    this.Mem.Copy(dst, src, bytes);
                }

                this.R[ESI] += bytes;
            }

            this.R[EDI] += bytes;
            this.R[ECX] = 0;
            return;
        }

        do
        {
            switch (kind)
            {
                case 0: this.WriteMem(this.R[EDI], s, this.ReadMem(this.R[ESI] + this.seg, s)); this.R[ESI] += (uint)step; this.R[EDI] += (uint)step; break;
                case 1: this.Sub(this.ReadMem(this.R[ESI] + this.seg, s), this.ReadMem(this.R[EDI], s), 0, s); this.R[ESI] += (uint)step; this.R[EDI] += (uint)step; break;
                case 2: this.WriteMem(this.R[EDI], s, this.R[EAX]); this.R[EDI] += (uint)step; break;
                case 3: this.SetReg(EAX, s, this.ReadMem(this.R[ESI] + this.seg, s)); this.R[ESI] += (uint)step; break;
                default: this.Sub(this.GetReg(EAX, s), this.ReadMem(this.R[EDI], s), 0, s); this.R[EDI] += (uint)step; break;
            }

            if (!rep)
            {
                return;
            }

            this.R[ECX]--;
            if (this.R[ECX] == 0)
            {
                return;
            }

            if (kind == 1 || kind == 4)
            {
                if (this.rep == 0xF3 && !this.ZF)
                {
                    return;
                }

                if (this.rep == 0xF2 && this.ZF)
                {
                    return;
                }
            }
        }
        while (true);
    }

    private void Daa()
    {
        uint al = this.R[EAX] & 0xFF;
        bool cf = this.CF;
        if ((al & 0xF) > 9 || this.AF)
        {
            al += 6;
            this.AF = true;
        }
        else
        {
            this.AF = false;
        }

        if ((this.R[EAX] & 0xFF) > 0x99 || cf)
        {
            al += 0x60;
            this.CF = true;
        }
        else
        {
            this.CF = false;
        }

        this.SetReg(EAX, 1, al);
        this.SetSZP(al, 1);
    }

    private void Das()
    {
        uint old = this.R[EAX] & 0xFF, al = old;
        bool cf = this.CF;
        if ((al & 0xF) > 9 || this.AF)
        {
            al -= 6;
            this.AF = true;
        }
        else
        {
            this.AF = false;
        }

        if (old > 0x99 || cf)
        {
            al -= 0x60;
            this.CF = true;
        }
        else
        {
            this.CF = false;
        }

        this.SetReg(EAX, 1, al);
        this.SetSZP(al, 1);
    }
}
