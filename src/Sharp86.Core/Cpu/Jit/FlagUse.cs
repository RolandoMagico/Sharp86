namespace Sharp86.Cpu.Jit;

/// <summary>How an instruction uses the arithmetic flags.</summary>
[Flags]
internal enum FlagUse
{
    None = 0,
    Read = 1,
    Write = 2,
    ReadWrite = 3,
}
