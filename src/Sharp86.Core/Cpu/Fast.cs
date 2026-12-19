using System.Runtime.CompilerServices;

namespace Sharp86.Cpu;

// Fast paths for the most frequent instructions with 32-bit operands (no 0x66/0xF2/0xF3 prefix). The operand size is
// a constant here, so the generic size switches fold away. Everything else goes to Execute.
public sealed partial class X86Cpu
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint E32() => _eIsReg ? Reg(_rm) : Mem.Read32(_ea);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void SetE32(uint v)
    {
        if (_eIsReg)
        {
            Reg(_rm) = v;
        }
        else
        {
            Mem.Write32(_ea, v);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint Alu32(int op, uint a, uint b)
    {
        uint res;
        switch (op)
        {
            case 0: res = a + b; _lop = LAdd; _lc = 0; break;
            case 1: res = a | b; _lop = LLogic; break;
            case 2:
                {
                    uint c = CF ? 1u : 0u;
                    res = a + b + c;
                    _lop = LAdd;
                    _lc = c;
                    break;
                }
            case 3:
                {
                    uint c = CF ? 1u : 0u;
                    res = a - b - c;
                    _lop = LSub;
                    _lc = c;
                    break;
                }
            case 4: res = a & b; _lop = LLogic; break;
            case 6: res = a ^ b; _lop = LLogic; break;
            default: res = a - b; _lop = LSub; _lc = 0; break; // SUB, CMP
        }
        _la = a;
        _lb = b;
        _lr = res;
        _lmask = 0xFFFFFFFF;
        _lsign = 0x80000000;
        _lazy = AllArith;
        return res;
    }

    /// <summary>Condition test that reads the lazy record directly when the last ALU operation set all flags.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool CondFast(int cc)
    {
        if (_lazy == AllArith && _lop == LSub && _lc == 0 && _lsign == 0x80000000)
        {
            uint a = _la, b = _lb;
            bool r = (cc >> 1) switch
            {
                1 => a < b,                     // B
                2 => a == b,                    // Z
                3 => a <= b,                    // BE
                6 => (int)a < (int)b,           // L
                7 => (int)a <= (int)b,          // LE
                _ => CondSlow(cc >> 1),
            };
            return (cc & 1) != 0 ? !r : r;
        }
        return Cond(cc);
    }

    bool CondSlow(int c) => Cond(c << 1);

    /// <summary>Executes a frequent instruction; returns false (without consuming bytes) for all others.</summary>
    bool ExecuteFast(byte op)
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
                    DecodeModRMInline();
                    int aluOp = op >> 3;
                    uint r = Alu32(aluOp, E32(), Reg(_reg));
                    if (aluOp != 7)
                    {
                        SetE32(r);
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
                    DecodeModRMInline();
                    int aluOp = op >> 3;
                    uint r = Alu32(aluOp, Reg(_reg), E32());
                    if (aluOp != 7)
                    {
                        Reg(_reg) = r;
                    }

                    return true;
                }
            case 0x83:
                {
                    DecodeModRMInline();
                    uint a = E32();
                    uint r = Alu32(_reg, a, (uint)(sbyte)Fetch8());
                    if (_reg != 7)
                    {
                        SetE32(r);
                    }

                    return true;
                }
            case 0x81:
                {
                    DecodeModRMInline();
                    uint a = E32();
                    uint r = Alu32(_reg, a, Fetch32());
                    if (_reg != 7)
                    {
                        SetE32(r);
                    }

                    return true;
                }
            case 0x85: DecodeModRMInline(); Alu32(4, E32(), Reg(_reg)); return true;
            case 0x05:
            case 0x0D:
            case 0x25:
            case 0x2D:
            case 0x35:
            case 0x3D:
                {
                    int aluOp = op >> 3;
                    uint r = Alu32(aluOp, Reg(EAX), Fetch32());
                    if (aluOp != 7)
                    {
                        Reg(EAX) = r;
                    }

                    return true;
                }
            case 0x3C: Alu(7, Reg(EAX) & 0xFF, Fetch8(), 1); return true;
            case 0xA8: Logic(Reg(EAX) & 0xFF & Fetch8(), 1); return true;
            case 0x38: DecodeModRMInline(); Alu(7, ReadE(1), GetReg(_reg, 1), 1); return true;
            case 0x3A: DecodeModRMInline(); Alu(7, GetReg(_reg, 1), ReadE(1), 1); return true;
            case 0x84: DecodeModRMInline(); Logic(ReadE(1) & GetReg(_reg, 1), 1); return true;
            case 0x80:
                {
                    DecodeModRMInline();
                    uint a = ReadE(1);
                    uint r = Alu(_reg, a, Fetch8(), 1);
                    if (_reg != 7)
                    {
                        WriteE(1, r);
                    }

                    return true;
                }
            case 0xC1:
            case 0xD1:
            case 0xD3:
                {
                    DecodeModRMInline();
                    uint v = E32();
                    int count = op == 0xC1 ? Fetch8() : op == 0xD1 ? 1 : (int)(Reg(ECX) & 0xFF);
                    SetE32(Shift(_reg, v, count, 4));
                    return true;
                }
            case 0xC6: DecodeModRMInline(); WriteE(1, Fetch8()); return true;
            case 0xC7: DecodeModRMInline(); SetE32(Fetch32()); return true;
            case 0xFF:
                {
                    DecodeModRMInline();
                    switch (_reg)
                    {
                        case 0: SetE32(Inc(E32(), 4)); return true;
                        case 1: SetE32(Dec(E32(), 4)); return true;
                        case 2:
                            {
                                uint t = E32();
                                Push32(Eip);
                                Eip = t;
                                return true;
                            }
                        case 4: Eip = E32(); return true;
                        case 6: Push32(E32()); return true;
                        default: throw Illegal("Far call/jmp");
                    }
                }
            case 0x88: DecodeModRMInline(); WriteE(1, GetReg(_reg, 1)); return true;
            case 0x89: DecodeModRMInline(); SetE32(Reg(_reg)); return true;
            case 0x8A: DecodeModRMInline(); SetReg(_reg, 1, ReadE(1)); return true;
            case 0x8B: DecodeModRMInline(); Reg(_reg) = E32(); return true;
            case 0x8D:
                DecodeModRMInline();
                if (_eIsReg)
                {
                    throw Illegal();
                }
                Reg(_reg) = _ea - _seg;
                return true;
            case 0x40:
            case 0x41:
            case 0x42:
            case 0x43:
            case 0x44:
            case 0x45:
            case 0x46:
            case 0x47:
                Reg(op - 0x40) = Inc(Reg(op - 0x40), 4); return true;
            case 0x48:
            case 0x49:
            case 0x4A:
            case 0x4B:
            case 0x4C:
            case 0x4D:
            case 0x4E:
            case 0x4F:
                Reg(op - 0x48) = Dec(Reg(op - 0x48), 4); return true;
            case 0x50:
            case 0x51:
            case 0x52:
            case 0x53:
            case 0x54:
            case 0x55:
            case 0x56:
            case 0x57:
                Push32(Reg(op - 0x50)); return true;
            case 0x58:
            case 0x59:
            case 0x5A:
            case 0x5B:
            case 0x5C:
            case 0x5D:
            case 0x5E:
            case 0x5F:
                {
                    uint v = Pop32();
                    Reg(op - 0x58) = v;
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
                    int d = (sbyte)Fetch8();
                    if (CondFast(op - 0x70))
                    {
                        Eip = (uint)(Eip + d);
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
                Reg(op - 0xB8) = Fetch32(); return true;
            case 0xC3: Eip = Pop32(); return true;
            case 0xE8:
                {
                    int d = (int)Fetch32();
                    Push32(Eip);
                    Eip = (uint)(Eip + d);
                    return true;
                }
            case 0xE9:
                {
                    int d = (int)Fetch32();
                    Eip = (uint)(Eip + d);
                    return true;
                }
            case 0xEB:
                {
                    int d = (sbyte)Fetch8();
                    Eip = (uint)(Eip + d);
                    return true;
                }
            case 0x0F:
                {
                    byte op2 = Fetch8();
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
                                int d = (int)Fetch32();
                                if (CondFast(op2 - 0x80))
                                {
                                    Eip = (uint)(Eip + d);
                                }

                                return true;
                            }
                        case 0xB6: DecodeModRMInline(); Reg(_reg) = ReadE(1); return true;
                        case 0xB7: DecodeModRMInline(); Reg(_reg) = ReadE(2); return true;
                        case 0xBE: DecodeModRMInline(); Reg(_reg) = (uint)(sbyte)ReadE(1); return true;
                        case 0xBF: DecodeModRMInline(); Reg(_reg) = (uint)(short)ReadE(2); return true;
                        default: Eip--; return false;
                    }
                }
            default: return false;
        }
    }
}
