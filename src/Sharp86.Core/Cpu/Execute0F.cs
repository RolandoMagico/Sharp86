using System.Numerics;

namespace Sharp86.Cpu;

public sealed partial class X86Cpu
{
    /// <summary>SSE control and status register (all exceptions masked by default).</summary>
    public uint Mxcsr = 0x1F80;

    private void Execute0F()
    {
        byte op = this.Fetch8();
        switch (op)
        {
            case 0x0B: this.Eip = this.InstrStart; throw new GuestException(GuestException.IllegalInstruction, $"UD2 at 0x{this.InstrStart:X8}");
            case 0x0D:
            case 0x18:
            case 0x19:
            case 0x1A:
            case 0x1B:
            case 0x1C:
            case 0x1D:
            case 0x1E:
            case 0x1F:
                this.DecodeModRM(); return; // prefetch / hint NOPs / ENDBR32
            case 0x31: // RDTSC
                {
                    ulong t = (ulong)Clock.ElapsedTicks * 10;
                    this.R[EAX] = (uint)t;
                    this.R[EDX] = (uint)(t >> 32);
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
                    this.DecodeModRM();
                    uint v = this.ReadE(this.OS);
                    if (this.Cond(op - 0x40))
                    {
                        this.SetReg(this.reg, this.OS, v);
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
                    int d = this.opSize ? (short)this.Fetch16() : (int)this.Fetch32();
                    if (this.Cond(op - 0x80))
                    {
                        this.Eip = (uint)(this.Eip + d);
                    }

                    return;
                }

            case 0x90: case 0x91: case 0x92: case 0x93: case 0x94: case 0x95: case 0x96: case 0x97: case 0x98: case 0x99: case 0x9A: case 0x9B: case 0x9C: case 0x9D: case 0x9E: case 0x9F: this.DecodeModRM(); this.WriteE(1, this.Cond(op - 0x90) ? 1u : 0u); return;
            case 0xA0: case 0xA8: this.PushOS(op == 0xA0 ? 0x53u : 0x2Bu); return;
            case 0xA1: case 0xA9: this.PopOS(); return;
            case 0xA2: this.Cpuid(); return;
            case 0xA3:
            case 0xAB:
            case 0xB3:
            case 0xBB:
                {
                    this.DecodeModRM();
                    int kind = op switch { 0xA3 => 0, 0xAB => 1, 0xB3 => 2, _ => 3 };
                    this.BitOp(kind, this.GetReg(this.reg, this.OS), true);
                    return;
                }

            case 0xBA:
                {
                    this.DecodeModRM();
                    if (this.reg < 4)
                    {
                        throw this.Illegal();
                    }

                    uint bit = this.Fetch8();
                    this.BitOp(this.reg - 4, bit, false);
                    return;
                }

            case 0xA4:
            case 0xA5:
            case 0xAC:
            case 0xAD:
                {
                    this.DecodeModRM();
                    int count = (op == 0xA4 || op == 0xAC) ? this.Fetch8() : (int)(this.R[ECX] & 0xFF);
                    this.ShiftDouble(op <= 0xA5, count);
                    return;
                }

            case 0xAE: this.Group15(); return;
            case 0xAF:
                {
                    this.DecodeModRM();
                    int s = this.OS;
                    this.SetReg(this.reg, s, this.IMul2(SignExtend(this.GetReg(this.reg, s), s), SignExtend(this.ReadE(s), s), s));
                    return;
                }

            case 0xB0:
            case 0xB1:
                {
                    this.DecodeModRM();
                    int s = op == 0xB0 ? 1 : this.OS;
                    uint dst = this.ReadE(s);
                    uint acc = this.GetReg(EAX, s);
                    this.Sub(acc, dst, 0, s);
                    if (this.ZF)
                    {
                        this.WriteE(s, this.GetReg(this.reg, s));
                    }
                    else
                    {
                        if (!this.eIsReg)
                        {
                            this.WriteE(s, dst);
                        }

                        this.SetReg(EAX, s, dst);
                    }

                    return;
                }

            case 0xB6: this.DecodeModRM(); this.SetReg(this.reg, this.OS, this.ReadE(1)); return;
            case 0xB7: this.DecodeModRM(); this.SetReg(this.reg, this.OS, this.ReadE(2)); return;
            case 0xBE: this.DecodeModRM(); this.SetReg(this.reg, this.OS, (uint)(sbyte)this.ReadE(1)); return;
            case 0xBF: this.DecodeModRM(); this.SetReg(this.reg, this.OS, (uint)(short)this.ReadE(2)); return;
            case 0xBC:
            case 0xBD:
                {
                    this.DecodeModRM();
                    int s = this.OS;
                    uint v = this.ReadE(s) & Mask(s);
                    if (this.rep == 0xF3)
                    {
                        // TZCNT/LZCNT (only if the guest uses them despite CPUID)
                        uint r = op == 0xBC
                            ? (v == 0 ? (uint)(s * 8) : (uint)BitOperations.TrailingZeroCount(v))
                            : (uint)(BitOperations.LeadingZeroCount(v) - (32 - (s * 8)));
                        this.CF = v == 0;
                        this.ZF = r == 0;
                        this.SetReg(this.reg, s, r);
                        return;
                    }

                    if (v == 0)
                    {
                        this.ZF = true;
                        return;
                    }

                    this.ZF = false;
                    this.SetReg(this.reg, s, op == 0xBC ? (uint)BitOperations.TrailingZeroCount(v) : (uint)(31 - BitOperations.LeadingZeroCount(v)));
                    return;
                }

            case 0xC0:
            case 0xC1:
                {
                    this.DecodeModRM();
                    int s = op == 0xC0 ? 1 : this.OS;
                    uint d = this.ReadE(s), src = this.GetReg(this.reg, s);
                    uint sum = this.Add(d, src, 0, s);
                    this.SetReg(this.reg, s, d);
                    this.WriteE(s, sum);
                    return;
                }

            case 0xC3: this.DecodeModRM(); this.RequireMem(); this.Mem.Write32(this.ea, this.R[this.reg]); return; // MOVNTI
            case 0xC7:
                {
                    this.DecodeModRM();
                    if (this.reg != 1)
                    {
                        throw this.Illegal();
                    }

                    this.RequireMem();
                    ulong cur = this.Mem.Read64(this.ea);
                    ulong cmp = ((ulong)this.R[EDX] << 32) | this.R[EAX];
                    if (cur == cmp)
                    {
                        this.Mem.Write64(this.ea, ((ulong)this.R[ECX] << 32) | this.R[EBX]);
                        this.ZF = true;
                    }
                    else
                    {
                        this.R[EAX] = (uint)cur;
                        this.R[EDX] = (uint)(cur >> 32);
                        this.ZF = false;
                    }

                    return;
                }

            case 0xC8: case 0xC9: case 0xCA: case 0xCB: case 0xCC: case 0xCD: case 0xCE: case 0xCF: this.R[op - 0xC8] = BinaryReverse(this.R[op - 0xC8]); return;
            case 0x05:
            case 0x34:
            case 0x35:
                this.Eip = this.InstrStart;
                throw new GuestException(GuestException.IllegalInstruction, $"Direct system call (SYSCALL/SYSENTER) at 0x{this.InstrStart:X8} is not supported");
        }

        if (this.TryExecuteSse(op))
        {
            return;
        }

        throw this.Illegal();
    }

    private static uint BinaryReverse(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    private void BitOp(int kind, uint bitOffset, bool fromRegister)
    {
        int s = this.OS;
        int bits = s * 8;
        uint v;
        uint addr = 0;
        int bit;
        if (this.eIsReg)
        {
            v = this.GetReg(this.rm, s);
            bit = (int)(bitOffset & (uint)(bits - 1));
        }
        else
        {
            if (fromRegister)
            {
                int off = SignExtend(bitOffset, s);
                addr = (uint)(this.ea + ((off >> (s == 4 ? 5 : 4)) * s));
                bit = off & (bits - 1);
            }
            else
            {
                addr = this.ea;
                bit = (int)(bitOffset & (uint)(bits - 1));
            }

            v = this.ReadMem(addr, s);
        }

        this.CF = ((v >> bit) & 1) != 0;
        if (kind == 0)
        {
            return;
        }

        uint nv = kind switch { 1 => v | (1u << bit), 2 => v & ~(1u << bit), _ => v ^ (1u << bit) };
        if (this.eIsReg)
        {
            this.SetReg(this.rm, s, nv);
        }
        else
        {
            this.WriteMem(addr, s, nv);
        }
    }

    private void ShiftDouble(bool left, int count)
    {
        int s = this.OS;
        count &= 31;
        if (count == 0)
        {
            return;
        }

        uint dst = this.ReadE(s), src = this.GetReg(this.reg, s);
        uint res;
        if (s == 4)
        {
            if (left)
            {
                res = (dst << count) | (src >> (32 - count));
                this.CF = ((dst >> (32 - count)) & 1) != 0;
            }
            else
            {
                res = (dst >> count) | (src << (32 - count));
                this.CF = ((dst >> (count - 1)) & 1) != 0;
            }
        }
        else
        {
            uint combined = left ? (dst << 16) | src : (src << 16) | dst;
            if (left)
            {
                ulong t = (ulong)combined << count;
                res = (uint)(t >> 16) & 0xFFFF;
                this.CF = ((combined >> (32 - count)) & 1) != 0;
            }
            else
            {
                res = (combined >> count) & 0xFFFF;
                this.CF = ((combined >> (count - 1)) & 1) != 0;
            }
        }

        this.OF = ((res ^ dst) & Sign(s)) != 0;
        this.SetSZP(res, s);
        this.WriteE(s, res);
    }

    private void Cpuid()
    {
        uint leaf = this.R[EAX];
        switch (leaf)
        {
            case 0:
                this.R[EAX] = 1;
                this.R[EBX] = 0x756E6547;
                this.R[EDX] = 0x49656E69;
                this.R[ECX] = 0x6C65746E; // "GenuineIntel"
                break;
            case 1:
                this.R[EAX] = 0x000006F6; // Family 6
                this.R[EBX] = 0x00010800;
                this.R[ECX] = 0;          // no SSE3/SSSE3/SSE4/AVX

                // FPU, TSC, CX8, CMOV, FXSR, SSE, SSE2
                this.R[EDX] = (1u << 0) | (1u << 4) | (1u << 8) | (1u << 15) | (1u << 24) | (1u << 25) | (1u << 26);
                break;
            case 0x80000000:
                this.R[EAX] = 0x80000000;
                this.R[EBX] = this.R[ECX] = this.R[EDX] = 0;
                break;
            default:
                this.R[EAX] = this.R[EBX] = this.R[ECX] = this.R[EDX] = 0;
                break;
        }
    }

    private void Group15()
    {
        byte peek = this.Mem.Read8(this.Eip);
        if (peek >= 0xE8)
        {
            this.Eip++;
            return;
        } // LFENCE / MFENCE / SFENCE

        this.DecodeModRM();
        switch (this.reg)
        {
            case 0: this.RequireMem(); this.FxSave(this.ea); return;
            case 1: this.RequireMem(); this.FxRstor(this.ea); return;
            case 2: this.RequireMem(); this.Mxcsr = this.Mem.Read32(this.ea); return;
            case 3: this.RequireMem(); this.Mem.Write32(this.ea, this.Mxcsr); return;
            case 7: return; // CLFLUSH
            default: throw this.Illegal();
        }
    }
}
