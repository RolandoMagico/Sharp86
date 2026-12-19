namespace Sharp86.Cpu.Jit;

/// <summary>How the block compiler handles an instruction.</summary>
internal enum InsnKind
{
    Native,      // compiled to IL
    NativeEnd,   // compiled; always leaves the linear path (JMP, CALL, RET)
    Fallback,    // executed by the interpreter from inside the block
    FallbackEnd, // executed by the interpreter, then the block ends
}
