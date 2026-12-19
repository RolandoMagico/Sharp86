namespace Sharp86.Cpu.Jit;

/// <summary>How the block compiler handles an instruction.</summary>
internal enum InsnKind
{
    /// <summary>Compiled to IL.</summary>
    Native,

    /// <summary>Compiled; always leaves the linear path (JMP, CALL, RET).</summary>
    NativeEnd,

    /// <summary>Executed by the interpreter from inside the block.</summary>
    Fallback,

    /// <summary>Executed by the interpreter, then the block ends.</summary>
    FallbackEnd,
}
