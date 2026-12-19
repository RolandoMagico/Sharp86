using Sharp86.Core;

namespace Sharp86.Cpu.Jit;

/// <summary>One decoded x86 instruction (32-bit code, flat model).</summary>
internal sealed class Insn
{
    /// <summary>Address of the instruction.</summary>
    public uint Addr;

    /// <summary>Length in bytes, including prefixes.</summary>
    public int Len;

    /// <summary>Gets the address of the following instruction.</summary>
    public uint Next => this.Addr + (uint)this.Len;

    /// <summary>First opcode byte (0x0F for two-byte opcodes).</summary>
    public byte Op;

    /// <summary>Second opcode byte after 0x0F.</summary>
    public byte Op2;

    /// <summary>Operand size prefix (0x66): 16-bit operands.</summary>
    public bool OpSize;

    /// <summary>Repeat prefix: 0, 0xF2 or 0xF3.</summary>
    public int Rep;

    /// <summary>Segment prefix: 0 = none, 1 = FS, 2 = GS.</summary>
    public int Seg;

    /// <summary>The instruction has a ModRM byte.</summary>
    public bool HasModRM;

    /// <summary>The mod field of the ModRM byte (3 = register operand).</summary>
    public int Mod;

    /// <summary>The reg field of the ModRM byte: a register or an opcode extension.</summary>
    public int Reg;

    /// <summary>The r/m field of the ModRM byte.</summary>
    public int Rm;

    /// <summary>Base register of the memory operand, -1 = none.</summary>
    public int Base = -1;

    /// <summary>Index register of the memory operand, -1 = none.</summary>
    public int Index = -1;

    /// <summary>Scale of the index register as a shift count (0..3).</summary>
    public int Scale;

    /// <summary>Displacement of the memory operand.</summary>
    public uint Disp;

    /// <summary>Gets a value indicating whether the r/m operand is a register instead of memory.</summary>
    public bool IsRegOperand => this.Mod == 3;

    /// <summary>First immediate (zero-extended raw value).</summary>
    public uint Imm;

    /// <summary>Size of the first immediate in bytes.</summary>
    public int ImmSize;

    /// <summary>Second immediate (ENTER, far pointers).</summary>
    public uint Imm2;

    /// <summary>The instruction may transfer control (or stop the CPU); a block must end after it.</summary>
    public bool ControlFlow;

    // Filled in by the block compiler

    /// <summary>How the instruction is executed.</summary>
    public InsnKind Kind;

    /// <summary>How the instruction uses the arithmetic flags.</summary>
    public FlagUse Flags;
}

/// <summary>How the block compiler handles an instruction.</summary>
internal enum InsnKind
{
    Native,      // compiled to IL
    NativeEnd,   // compiled; always leaves the linear path (JMP, CALL, RET)
    Fallback,    // executed by the interpreter from inside the block
    FallbackEnd, // executed by the interpreter, then the block ends
}

/// <summary>How an instruction uses the arithmetic flags.</summary>
[Flags]
internal enum FlagUse
{
    None = 0,
    Read = 1,
    Write = 2,
    ReadWrite = 3,
}

/// <summary>
/// Length decoder for the 32-bit x86 instruction set: finds prefixes, ModRM/SIB/displacement and immediates.
/// Returns null for byte sequences it does not know (the interpreter then handles them).
/// </summary>
internal static class Decoder
{
    /// <summary>Decodes the instruction at an address.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="addr">Address of the instruction.</param>
    /// <returns>The instruction, or null if it is unknown.</returns>
    public static Insn? Decode(Memory mem, uint addr)
    {
        var d = new Insn { Addr = addr };
        uint p = addr;
        byte Next() => mem.Read8(p++);
        try
        {
            byte op;
            int prefixes = 0;
            while (true)
            {
                op = Next();
                if (++prefixes > 14)
                {
                    return null;
                }

                switch (op)
                {
                    case 0x66: d.OpSize = true; continue;
                    case 0xF2: case 0xF3: d.Rep = op; continue;
                    case 0xF0: case 0x26: case 0x2E: case 0x36: case 0x3E: continue;
                    case 0x64: d.Seg = 1; continue;
                    case 0x65: d.Seg = 2; continue;
                    case 0x67: return null; // 16-bit addressing is not supported
                }

                break;
            }

            d.Op = op;
            bool modrm;
            int imm;
            if (op == 0x0F)
            {
                d.Op2 = Next();
                if (d.Op2 == 0x38)
                {
                    Next();
                    modrm = true;
                    imm = 0;
                }
                else if (d.Op2 == 0x3A)
                {
                    Next();
                    modrm = true;
                    imm = 1;
                }
                else if (!TwoByte(d.Op2, out modrm, out imm, out d.ControlFlow))
                {
                    return null;
                }
            }
            else if (!OneByte(op, d.OpSize, out modrm, out imm, out d.ControlFlow))
            {
                return null;
            }

            if (modrm)
            {
                d.HasModRM = true;
                byte m = Next();
                d.Mod = m >> 6;
                d.Reg = (m >> 3) & 7;
                d.Rm = m & 7;
                if (d.Mod != 3)
                {
                    if (d.Rm == 4)
                    {
                        byte sib = Next();
                        d.Scale = sib >> 6;
                        int idx = (sib >> 3) & 7, bas = sib & 7;
                        if (idx != 4)
                        {
                            d.Index = idx;
                        }

                        if (bas == 5 && d.Mod == 0)
                        {
                            d.Disp = Read32(mem, ref p);
                        }
                        else
                        {
                            d.Base = bas;
                        }
                    }
                    else if (d.Rm == 5 && d.Mod == 0)
                    {
                        d.Disp = Read32(mem, ref p);
                    }
                    else
                    {
                        d.Base = d.Rm;
                    }

                    if (d.Mod == 1)
                    {
                        d.Disp += (uint)(sbyte)Next();
                    }
                    else if (d.Mod == 2)
                    {
                        d.Disp += Read32(mem, ref p);
                    }
                }

                // Group 3: TEST has an immediate, the other forms do not
                if (op == 0xF6 && d.Reg <= 1)
                {
                    imm = 1;
                }

                if (op == 0xF7 && d.Reg <= 1)
                {
                    imm = d.OpSize ? 2 : 4;
                }

                if (op == 0xFF && d.Reg >= 2 && d.Reg <= 5)
                {
                    d.ControlFlow = true;
                }
            }

            switch (imm)
            {
                case 1: d.Imm = Next(); d.ImmSize = 1; break;
                case 2: d.Imm = (uint)(Next() | (Next() << 8)); d.ImmSize = 2; break;
                case 4: d.Imm = Read32(mem, ref p); d.ImmSize = 4; break;
                case 3: // ENTER imm16, imm8
                    d.Imm = (uint)(Next() | (Next() << 8)); d.Imm2 = Next(); d.ImmSize = 2; break;
                case 6: // far pointer
                    d.Imm = Read32(mem, ref p); d.Imm2 = (uint)(Next() | (Next() << 8)); d.ImmSize = 4; break;
            }

            d.Len = (int)(p - addr);
            return d.Len <= 15 ? d : null;
        }
        catch (MemoryFault)
        {
            return null;
        }
    }

    private static uint Read32(Memory mem, ref uint p)
    {
        uint v = mem.Read32(p);
        p += 4;
        return v;
    }

    /// <summary>Operand layout of the one-byte opcodes. imm: 0, 1, 2, 4, 3 = ENTER, 6 = far pointer.</summary>
    private static bool OneByte(byte op, bool opSize, out bool modrm, out int imm, out bool control)
    {
        int z = opSize ? 2 : 4;
        modrm = false;
        imm = 0;
        control = false;
        if (op < 0x40)
        {
            switch (op & 7)
            {
                case 0: case 1: case 2: case 3: modrm = true; return true;
                case 4: imm = 1; return true;
                case 5: imm = z; return true;
                default: return op != 0x0F; // push/pop seg, DAA/DAS/AAA/AAS (prefixes never get here)
            }
        }

        switch (op)
        {
            case <= 0x61: return true;                        // INC/DEC/PUSH/POP reg, PUSHAD/POPAD
            case 0x62: case 0x63: modrm = true; return true;
            case 0x68: imm = z; return true;
            case 0x69: modrm = true; imm = z; return true;
            case 0x6A: imm = 1; return true;
            case 0x6B: modrm = true; imm = 1; return true;
            case <= 0x6F: return true;                        // INS/OUTS
            case <= 0x7F: imm = 1; control = true; return true; // Jcc rel8
            case 0x80: case 0x82: case 0x83: modrm = true; imm = 1; return true;
            case 0x81: modrm = true; imm = z; return true;
            case <= 0x8F: modrm = true; return true;
            case 0x9A: imm = 6; control = true; return true;
            case <= 0x9F: return true;
            case <= 0xA3: imm = 4; return true;               // MOV moffs
            case 0xA8: imm = 1; return true;
            case 0xA9: imm = z; return true;
            case <= 0xAF: return true;                        // string instructions
            case <= 0xB7: imm = 1; return true;
            case <= 0xBF: imm = z; return true;
            case 0xC0: case 0xC1: modrm = true; imm = 1; return true;
            case 0xC2: imm = 2; control = true; return true;
            case 0xC3: control = true; return true;
            case 0xC4: case 0xC5: modrm = true; return true;
            case 0xC6: modrm = true; imm = 1; return true;
            case 0xC7: modrm = true; imm = z; return true;
            case 0xC8: imm = 3; return true;
            case 0xC9: return true;
            case 0xCA: imm = 2; control = true; return true;
            case 0xCB: case 0xCC: case 0xCE: case 0xCF: control = true; return true;
            case 0xCD: imm = 1; control = true; return true;
            case <= 0xD3: modrm = true; return true;
            case 0xD4: case 0xD5: imm = 1; return true;
            case 0xD6: case 0xD7: return true;
            case <= 0xDF: modrm = true; return true;          // x87
            case <= 0xE3: imm = 1; control = true; return true; // LOOP/JECXZ
            case <= 0xE7: imm = 1; return true;               // IN/OUT imm8
            case 0xE8: case 0xE9: imm = z; control = true; return true;
            case 0xEA: imm = 6; control = true; return true;
            case 0xEB: imm = 1; control = true; return true;
            case <= 0xEF: return true;
            case 0xF4: control = true; return true;           // HLT
            case 0xF5: return true;
            case 0xF6: case 0xF7: modrm = true; return true;  // immediate depends on ModRM.reg
            case <= 0xFD: return true;
            default: modrm = true; return true;               // 0xFE, 0xFF (every byte value is covered)
        }
    }

    /// <summary>Operand layout of the 0F xx opcodes the interpreter knows.</summary>
    private static bool TwoByte(byte op, out bool modrm, out int imm, out bool control)
    {
        modrm = false;
        imm = 0;
        control = false;
        switch (op)
        {
            case 0x00: case 0x01: case 0x0D: modrm = true; return true;
            case 0x0B: control = true; return true;           // UD2
            case >= 0x10 and <= 0x17: modrm = true; return true;
            case >= 0x18 and <= 0x1F: modrm = true; return true;
            case >= 0x28 and <= 0x2F: modrm = true; return true;
            case 0x31: case 0xA2: case 0x77: return true;     // RDTSC, CPUID, EMMS
            case >= 0x40 and <= 0x4F: modrm = true; return true;
            case >= 0x50 and <= 0x6F: modrm = true; return true;
            case >= 0x70 and <= 0x73: modrm = true; imm = 1; return true;
            case >= 0x74 and <= 0x76: modrm = true; return true;
            case 0x7E: case 0x7F: modrm = true; return true;
            case >= 0x80 and <= 0x8F: imm = 4; control = true; return true;
            case >= 0x90 and <= 0x9F: modrm = true; return true;
            case 0xA0: case 0xA1: case 0xA8: case 0xA9: return true;
            case 0xA3: case 0xAB: case 0xB3: case 0xBB: case 0xA5: case 0xAD: modrm = true; return true;
            case 0xA4: case 0xAC: case 0xBA: modrm = true; imm = 1; return true;
            case 0xAE: case 0xAF: case 0xB0: case 0xB1: modrm = true; return true;
            case 0xB6: case 0xB7: case 0xBE: case 0xBF: case 0xBC: case 0xBD: case 0xB8: modrm = true; return true;
            case 0xC0: case 0xC1: case 0xC3: case 0xC7: modrm = true; return true;
            case 0xC2: case 0xC4: case 0xC5: case 0xC6: modrm = true; imm = 1; return true;
            case >= 0xC8 and <= 0xCF: return true;            // BSWAP
            case >= 0xD0 and <= 0xFE: modrm = true; return true;
            default: return false;
        }
    }
}
