namespace Sharp86.Cpu.Jit;

/// <summary>One decoded x86 instruction (32-bit code, flat model).</summary>
internal sealed class Insn
{
    /// <summary>Address of the instruction.</summary>
    public uint Addr;

    /// <summary>Length in bytes, including prefixes.</summary>
    public int Len;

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

    /// <summary>Gets the address of the following instruction.</summary>
    public uint Next => this.Addr + (uint)this.Len;

    /// <summary>Gets a value indicating whether the r/m operand is a register instead of memory.</summary>
    public bool IsRegOperand => this.Mod == 3;
}
