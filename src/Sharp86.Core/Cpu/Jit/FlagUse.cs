namespace Sharp86.Cpu.Jit;

/// <summary>How an instruction uses the arithmetic flags.</summary>
[Flags]
internal enum FlagUse
{
    /// <summary>The flags are neither read nor written.</summary>
    None = 0,

    /// <summary>The instruction reads flags.</summary>
    Read = 1,

    /// <summary>The instruction writes flags.</summary>
    Write = 2,

    /// <summary>The instruction reads and writes flags.</summary>
    ReadWrite = 3,
}
