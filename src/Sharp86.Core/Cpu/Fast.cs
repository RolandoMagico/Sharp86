using System.Runtime.CompilerServices;

namespace Sharp86.Cpu;

// Fast paths for the most frequent instructions with 32-bit operands (no 0x66/0xF2/0xF3 prefix). The operand size is
// a constant here, so the generic size switches fold away. Everything else goes to Execute.
public sealed partial class X86Cpu
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint E32() => this.eIsReg ? this.Reg(this.rm) : this.Mem.Read32(this.ea);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SetE32(uint v)
    {
        if (this.eIsReg)
        {
            this.Reg(this.rm) = v;
        }
        else
        {
            this.Mem.Write32(this.ea, v);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private uint Alu32(int op, uint a, uint b)
    {
        uint res;
        switch (op)
        {
            case 0: res = a + b; this.lop = LAdd; this.lc = 0; break;
            case 1: res = a | b; this.lop = LLogic; break;
            case 2:
                {
                    uint c = this.CF ? 1u : 0u;
                    res = a + b + c;
                    this.lop = LAdd;
                    this.lc = c;
                    break;
                }

            case 3:
                {
                    uint c = this.CF ? 1u : 0u;
                    res = a - b - c;
                    this.lop = LSub;
                    this.lc = c;
                    break;
                }

            case 4: res = a & b; this.lop = LLogic; break;
            case 6: res = a ^ b; this.lop = LLogic; break;
            default: res = a - b; this.lop = LSub; this.lc = 0; break; // SUB, CMP
        }

        this.la = a;
        this.lb = b;
        this.lr = res;
        this.lmask = 0xFFFFFFFF;
        this.lsign = 0x80000000;
        this.lazy = AllArith;
        return res;
    }

    /// <summary>Condition test that reads the lazy record directly when the last ALU operation set all flags.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CondFast(int cc)
    {
        if (this.lazy == AllArith && this.lop == LSub && this.lc == 0 && this.lsign == 0x80000000)
        {
            uint a = this.la, b = this.lb;
            bool r = (cc >> 1) switch
            {
                1 => a < b,                     // B
                2 => a == b,                    // Z
                3 => a <= b,                    // BE
                6 => (int)a < (int)b,           // L
                7 => (int)a <= (int)b,          // LE
                _ => this.CondSlow(cc >> 1),
            };
            return (cc & 1) != 0 ? !r : r;
        }

        return this.Cond(cc);
    }

    private bool CondSlow(int c) => this.Cond(c << 1);

    /// <summary>Executes a frequent instruction; returns false (without consuming bytes) for all others.</summary>
    private bool ExecuteFast(byte op)
    {
        switch (op)
        {
            case 0x01:
            case 0x09:
            case 0x11:
            case 0x19:
            case 0x21:
            case 0x29:
            case 0x31:
            case 0x39:
                {
                    this.DecodeModRMInline();
                    int aluOp = op >> 3;
                    uint r = this.Alu32(aluOp, this.E32(), this.Reg(this.reg));
                    if (aluOp != 7)
                    {
                        this.SetE32(r);
                    }

                    return true;
                }

            case 0x03:
            case 0x0B:
            case 0x13:
            case 0x1B:
            case 0x23:
            case 0x2B:
            case 0x33:
            case 0x3B:
                {
                    this.DecodeModRMInline();
                    int aluOp = op >> 3;
                    uint r = this.Alu32(aluOp, this.Reg(this.reg), this.E32());
                    if (aluOp != 7)
                    {
                        this.Reg(this.reg) = r;
                    }

                    return true;
                }

            case 0x83:
                {
                    this.DecodeModRMInline();
                    uint a = this.E32();
                    uint r = this.Alu32(this.reg, a, (uint)(sbyte)this.Fetch8());
                    if (this.reg != 7)
                    {
                        this.SetE32(r);
                    }

                    return true;
                }

            case 0x81:
                {
                    this.DecodeModRMInline();
                    uint a = this.E32();
                    uint r = this.Alu32(this.reg, a, this.Fetch32());
                    if (this.reg != 7)
                    {
                        this.SetE32(r);
                    }

                    return true;
                }

            case 0x85: this.DecodeModRMInline(); this.Alu32(4, this.E32(), this.Reg(this.reg)); return true;
            case 0x05:
            case 0x0D:
            case 0x25:
            case 0x2D:
            case 0x35:
            case 0x3D:
                {
                    int aluOp = op >> 3;
                    uint r = this.Alu32(aluOp, this.Reg(EAX), this.Fetch32());
                    if (aluOp != 7)
                    {
                        this.Reg(EAX) = r;
                    }

                    return true;
                }

            case 0x3C: this.Alu(7, this.Reg(EAX) & 0xFF, this.Fetch8(), 1); return true;
            case 0xA8: this.Logic(this.Reg(EAX) & 0xFF & this.Fetch8(), 1); return true;
            case 0x38: this.DecodeModRMInline(); this.Alu(7, this.ReadE(1), this.GetReg(this.reg, 1), 1); return true;
            case 0x3A: this.DecodeModRMInline(); this.Alu(7, this.GetReg(this.reg, 1), this.ReadE(1), 1); return true;
            case 0x84: this.DecodeModRMInline(); this.Logic(this.ReadE(1) & this.GetReg(this.reg, 1), 1); return true;
            case 0x80:
                {
                    this.DecodeModRMInline();
                    uint a = this.ReadE(1);
                    uint r = this.Alu(this.reg, a, this.Fetch8(), 1);
                    if (this.reg != 7)
                    {
                        this.WriteE(1, r);
                    }

                    return true;
                }

            case 0xC1:
            case 0xD1:
            case 0xD3:
                {
                    this.DecodeModRMInline();
                    uint v = this.E32();
                    int count = op == 0xC1 ? this.Fetch8() : op == 0xD1 ? 1 : (int)(this.Reg(ECX) & 0xFF);
                    this.SetE32(this.Shift(this.reg, v, count, 4));
                    return true;
                }

            case 0xC6: this.DecodeModRMInline(); this.WriteE(1, this.Fetch8()); return true;
            case 0xC7: this.DecodeModRMInline(); this.SetE32(this.Fetch32()); return true;
            case 0xFF:
                {
                    this.DecodeModRMInline();
                    switch (this.reg)
                    {
                        case 0: this.SetE32(this.Inc(this.E32(), 4)); return true;
                        case 1: this.SetE32(this.Dec(this.E32(), 4)); return true;
                        case 2:
                            {
                                uint t = this.E32();
                                this.Push32(this.Eip);
                                this.Eip = t;
                                return true;
                            }

                        case 4: this.Eip = this.E32(); return true;
                        case 6: this.Push32(this.E32()); return true;
                        default: throw this.Illegal("Far call/jmp");
                    }
                }

            case 0x88: this.DecodeModRMInline(); this.WriteE(1, this.GetReg(this.reg, 1)); return true;
            case 0x89: this.DecodeModRMInline(); this.SetE32(this.Reg(this.reg)); return true;
            case 0x8A: this.DecodeModRMInline(); this.SetReg(this.reg, 1, this.ReadE(1)); return true;
            case 0x8B: this.DecodeModRMInline(); this.Reg(this.reg) = this.E32(); return true;
            case 0x8D:
                this.DecodeModRMInline();
                if (this.eIsReg)
                {
                    throw this.Illegal();
                }

                this.Reg(this.reg) = this.ea - this.seg;
                return true;
            case 0x40:
            case 0x41:
            case 0x42:
            case 0x43:
            case 0x44:
            case 0x45:
            case 0x46:
            case 0x47:
                this.Reg(op - 0x40) = this.Inc(this.Reg(op - 0x40), 4); return true;
            case 0x48:
            case 0x49:
            case 0x4A:
            case 0x4B:
            case 0x4C:
            case 0x4D:
            case 0x4E:
            case 0x4F:
                this.Reg(op - 0x48) = this.Dec(this.Reg(op - 0x48), 4); return true;
            case 0x50:
            case 0x51:
            case 0x52:
            case 0x53:
            case 0x54:
            case 0x55:
            case 0x56:
            case 0x57:
                this.Push32(this.Reg(op - 0x50)); return true;
            case 0x58:
            case 0x59:
            case 0x5A:
            case 0x5B:
            case 0x5C:
            case 0x5D:
            case 0x5E:
            case 0x5F:
                {
                    uint v = this.Pop32();
                    this.Reg(op - 0x58) = v;
                    return true;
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
                    if (this.CondFast(op - 0x70))
                    {
                        this.Eip = (uint)(this.Eip + d);
                    }

                    return true;
                }

            case 0xB8:
            case 0xB9:
            case 0xBA:
            case 0xBB:
            case 0xBC:
            case 0xBD:
            case 0xBE:
            case 0xBF:
                this.Reg(op - 0xB8) = this.Fetch32(); return true;
            case 0xC3: this.Eip = this.Pop32(); return true;
            case 0xE8:
                {
                    int d = (int)this.Fetch32();
                    this.Push32(this.Eip);
                    this.Eip = (uint)(this.Eip + d);
                    return true;
                }

            case 0xE9:
                {
                    int d = (int)this.Fetch32();
                    this.Eip = (uint)(this.Eip + d);
                    return true;
                }

            case 0xEB:
                {
                    int d = (sbyte)this.Fetch8();
                    this.Eip = (uint)(this.Eip + d);
                    return true;
                }

            case 0x0F:
                {
                    byte op2 = this.Fetch8();
                    switch (op2)
                    {
                        case 0x80:
                        case 0x81:
                        case 0x82:
                        case 0x83:
                        case 0x84:
                        case 0x85:
                        case 0x86:
                        case 0x87:
                        case 0x88:
                        case 0x89:
                        case 0x8A:
                        case 0x8B:
                        case 0x8C:
                        case 0x8D:
                        case 0x8E:
                        case 0x8F:
                            {
                                int d = (int)this.Fetch32();
                                if (this.CondFast(op2 - 0x80))
                                {
                                    this.Eip = (uint)(this.Eip + d);
                                }

                                return true;
                            }

                        case 0xB6: this.DecodeModRMInline(); this.Reg(this.reg) = this.ReadE(1); return true;
                        case 0xB7: this.DecodeModRMInline(); this.Reg(this.reg) = this.ReadE(2); return true;
                        case 0xBE: this.DecodeModRMInline(); this.Reg(this.reg) = (uint)(sbyte)this.ReadE(1); return true;
                        case 0xBF: this.DecodeModRMInline(); this.Reg(this.reg) = (uint)(short)this.ReadE(2); return true;
                        default: this.Eip--; return false;
                    }
                }

            default: return false;
        }
    }
}
