using System.Numerics;

namespace Sharp86.Cpu;

public sealed partial class X86Cpu
{
    public uint Mxcsr = 0x1F80;

    void Execute0F()
    {
        byte op = Fetch8();
        switch (op)
        {
            case 0x0B: Eip = InstrStart; throw new GuestException(GuestException.IllegalInstruction, $"UD2 at 0x{InstrStart:X8}");
            case 0x0D:
            case 0x18:
            case 0x19:
            case 0x1A:
            case 0x1B:
            case 0x1C:
            case 0x1D:
            case 0x1E:
            case 0x1F:
                DecodeModRM(); return; // prefetch / hint NOPs / ENDBR32
            case 0x31: // RDTSC
                {
                    ulong t = (ulong)Clock.ElapsedTicks * 10;
                    R[EAX] = (uint)t;
                    R[EDX] = (uint)(t >> 32);
                    return;
                }
            case 0x40:
            case 0x41:
            case 0x42:
            case 0x43:
            case 0x44:
            case 0x45:
            case 0x46:
            case 0x47:
            case 0x48:
            case 0x49:
            case 0x4A:
            case 0x4B:
            case 0x4C:
            case 0x4D:
            case 0x4E:
            case 0x4F:
                {
                    DecodeModRM();
                    uint v = ReadE(OS);
                    if (Cond(op - 0x40))
                    {
                        SetReg(_reg, OS, v);
                    }

                    return;
                }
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
                    int d = _opSize ? (short)Fetch16() : (int)Fetch32();
                    if (Cond(op - 0x80))
                    {
                        Eip = (uint)(Eip + d);
                    }

                    return;
                }
            case 0x90: case 0x91: case 0x92: case 0x93: case 0x94: case 0x95: case 0x96: case 0x97: case 0x98: case 0x99: case 0x9A: case 0x9B: case 0x9C: case 0x9D: case 0x9E: case 0x9F: DecodeModRM(); WriteE(1, Cond(op - 0x90) ? 1u : 0u); return;
            case 0xA0: case 0xA8: PushOS(op == 0xA0 ? 0x53u : 0x2Bu); return;
            case 0xA1: case 0xA9: PopOS(); return;
            case 0xA2: Cpuid(); return;
            case 0xA3:
            case 0xAB:
            case 0xB3:
            case 0xBB:
                {
                    DecodeModRM();
                    int kind = op switch { 0xA3 => 0, 0xAB => 1, 0xB3 => 2, _ => 3 };
                    BitOp(kind, GetReg(_reg, OS), true);
                    return;
                }
            case 0xBA:
                {
                    DecodeModRM();
                    if (_reg < 4)
                    {
                        throw Illegal();
                    }

                    uint bit = Fetch8();
                    BitOp(_reg - 4, bit, false);
                    return;
                }
            case 0xA4:
            case 0xA5:
            case 0xAC:
            case 0xAD:
                {
                    DecodeModRM();
                    int count = (op == 0xA4 || op == 0xAC) ? Fetch8() : (int)(R[ECX] & 0xFF);
                    ShiftDouble(op <= 0xA5, count);
                    return;
                }
            case 0xAE: Group15(); return;
            case 0xAF:
                {
                    DecodeModRM();
                    int s = OS;
                    SetReg(_reg, s, IMul2(SignExtend(GetReg(_reg, s), s), SignExtend(ReadE(s), s), s));
                    return;
                }
            case 0xB0:
            case 0xB1:
                {
                    DecodeModRM();
                    int s = op == 0xB0 ? 1 : OS;
                    uint dst = ReadE(s);
                    uint acc = GetReg(EAX, s);
                    Sub(acc, dst, 0, s);
                    if (ZF)
                    {
                        WriteE(s, GetReg(_reg, s));
                    }
                    else
                    {
                        if (!_eIsReg)
                        {
                            WriteE(s, dst);
                        }

                        SetReg(EAX, s, dst);
                    }
                    return;
                }
            case 0xB6: DecodeModRM(); SetReg(_reg, OS, ReadE(1)); return;
            case 0xB7: DecodeModRM(); SetReg(_reg, OS, ReadE(2)); return;
            case 0xBE: DecodeModRM(); SetReg(_reg, OS, (uint)(sbyte)ReadE(1)); return;
            case 0xBF: DecodeModRM(); SetReg(_reg, OS, (uint)(short)ReadE(2)); return;
            case 0xBC:
            case 0xBD:
                {
                    DecodeModRM();
                    int s = OS;
                    uint v = ReadE(s) & Mask(s);
                    if (_rep == 0xF3)
                    {
                        // TZCNT/LZCNT (only if the guest uses them despite CPUID)
                        uint r = op == 0xBC ? (v == 0 ? (uint)(s * 8) : (uint)BitOperations.TrailingZeroCount(v))
                                            : (uint)(BitOperations.LeadingZeroCount(v) - (32 - s * 8));
                        CF = v == 0;
                        ZF = r == 0;
                        SetReg(_reg, s, r);
                        return;
                    }
                    if (v == 0)
                    {
                        ZF = true;
                        return;
                    }
                    ZF = false;
                    SetReg(_reg, s, op == 0xBC ? (uint)BitOperations.TrailingZeroCount(v) : (uint)(31 - BitOperations.LeadingZeroCount(v)));
                    return;
                }
            case 0xC0:
            case 0xC1:
                {
                    DecodeModRM();
                    int s = op == 0xC0 ? 1 : OS;
                    uint d = ReadE(s), src = GetReg(_reg, s);
                    uint sum = Add(d, src, 0, s);
                    SetReg(_reg, s, d);
                    WriteE(s, sum);
                    return;
                }
            case 0xC3: DecodeModRM(); RequireMem(); Mem.Write32(_ea, R[_reg]); return; // MOVNTI
            case 0xC7:
                {
                    DecodeModRM();
                    if (_reg != 1)
                    {
                        throw Illegal();
                    }

                    RequireMem();
                    ulong cur = Mem.Read64(_ea);
                    ulong cmp = ((ulong)R[EDX] << 32) | R[EAX];
                    if (cur == cmp)
                    {
                        Mem.Write64(_ea, ((ulong)R[ECX] << 32) | R[EBX]);
                        ZF = true;
                    }
                    else
                    {
                        R[EAX] = (uint)cur;
                        R[EDX] = (uint)(cur >> 32);
                        ZF = false;
                    }
                    return;
                }
            case 0xC8: case 0xC9: case 0xCA: case 0xCB: case 0xCC: case 0xCD: case 0xCE: case 0xCF: R[op - 0xC8] = BinaryReverse(R[op - 0xC8]); return;
            case 0x05:
            case 0x34:
            case 0x35:
                Eip = InstrStart;
                throw new GuestException(GuestException.IllegalInstruction, $"Direct system call (SYSCALL/SYSENTER) at 0x{InstrStart:X8} is not supported");
        }
        if (TryExecuteSse(op))
        {
            return;
        }

        throw Illegal();
    }

    static uint BinaryReverse(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    void BitOp(int kind, uint bitOffset, bool fromRegister)
    {
        int s = OS;
        int bits = s * 8;
        uint v;
        uint addr = 0;
        int bit;
        if (_eIsReg)
        {
            v = GetReg(_rm, s);
            bit = (int)(bitOffset & (uint)(bits - 1));
        }
        else
        {
            if (fromRegister)
            {
                int off = SignExtend(bitOffset, s);
                addr = (uint)(_ea + (off >> (s == 4 ? 5 : 4)) * s);
                bit = off & (bits - 1);
            }
            else
            {
                addr = _ea;
                bit = (int)(bitOffset & (uint)(bits - 1));
            }
            v = ReadMem(addr, s);
        }
        CF = ((v >> bit) & 1) != 0;
        if (kind == 0)
        {
            return;
        }

        uint nv = kind switch { 1 => v | (1u << bit), 2 => v & ~(1u << bit), _ => v ^ (1u << bit) };
        if (_eIsReg)
        {
            SetReg(_rm, s, nv);
        }
        else
        {
            WriteMem(addr, s, nv);
        }
    }

    void ShiftDouble(bool left, int count)
    {
        int s = OS;
        count &= 31;
        if (count == 0)
        {
            return;
        }

        uint dst = ReadE(s), src = GetReg(_reg, s);
        uint res;
        if (s == 4)
        {
            if (left)
            {
                res = (dst << count) | (src >> (32 - count));
                CF = ((dst >> (32 - count)) & 1) != 0;
            }
            else
            {
                res = (dst >> count) | (src << (32 - count));
                CF = ((dst >> (count - 1)) & 1) != 0;
            }
        }
        else
        {
            uint combined = left ? (dst << 16) | src : (src << 16) | dst;
            if (left)
            {
                ulong t = (ulong)combined << count;
                res = (uint)(t >> 16) & 0xFFFF;
                CF = ((combined >> (32 - count)) & 1) != 0;
            }
            else
            {
                res = (combined >> count) & 0xFFFF;
                CF = ((combined >> (count - 1)) & 1) != 0;
            }
        }
        OF = ((res ^ dst) & Sign(s)) != 0;
        SetSZP(res, s);
        WriteE(s, res);
    }

    void Cpuid()
    {
        uint leaf = R[EAX];
        switch (leaf)
        {
            case 0:
                R[EAX] = 1;
                R[EBX] = 0x756E6547;
                R[EDX] = 0x49656E69;
                R[ECX] = 0x6C65746E; // "GenuineIntel"
                break;
            case 1:
                R[EAX] = 0x000006F6; // Family 6
                R[EBX] = 0x00010800;
                R[ECX] = 0;          // no SSE3/SSSE3/SSE4/AVX
                // FPU, TSC, CX8, CMOV, FXSR, SSE, SSE2
                R[EDX] = (1u << 0) | (1u << 4) | (1u << 8) | (1u << 15) | (1u << 24) | (1u << 25) | (1u << 26);
                break;
            case 0x80000000:
                R[EAX] = 0x80000000;
                R[EBX] = R[ECX] = R[EDX] = 0;
                break;
            default:
                R[EAX] = R[EBX] = R[ECX] = R[EDX] = 0;
                break;
        }
    }

    void Group15()
    {
        byte peek = Mem.Read8(Eip);
        if (peek >= 0xE8)
        {
            Eip++;
            return;
        } // LFENCE / MFENCE / SFENCE
        DecodeModRM();
        switch (_reg)
        {
            case 0: RequireMem(); FxSave(_ea); return;
            case 1: RequireMem(); FxRstor(_ea); return;
            case 2: RequireMem(); Mxcsr = Mem.Read32(_ea); return;
            case 3: RequireMem(); Mem.Write32(_ea, Mxcsr); return;
            case 7: return; // CLFLUSH
            default: throw Illegal();
        }
    }
}
