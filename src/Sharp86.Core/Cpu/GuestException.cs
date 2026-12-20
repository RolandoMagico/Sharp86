namespace Sharp86.Cpu;

/// <summary>A CPU exception raised by guest code (translated into a Windows SEH exception).</summary>
/// <param name="code">Exception code (NTSTATUS).</param>
/// <param name="message">Description for the log.</param>
/// <param name="info">Additional parameters of the exception.</param>
public sealed class GuestException(uint code, string message, params uint[] info) : Exception(message)
{
    /// <summary>Access to an address that is not mapped.</summary>
    public const uint AccessViolation = 0xC0000005;

    /// <summary>Invalid or unsupported instruction.</summary>
    public const uint IllegalInstruction = 0xC000001D;

    /// <summary>Instruction that is only allowed in kernel mode.</summary>
    public const uint PrivilegedInstruction = 0xC0000096;

    /// <summary>Integer division by zero.</summary>
    public const uint IntDivideByZero = 0xC0000094;

    /// <summary>The quotient of an integer division does not fit into the target register.</summary>
    public const uint IntOverflow = 0xC0000095;

    /// <summary>Breakpoint (INT3).</summary>
    public const uint Breakpoint = 0x80000003;

    /// <summary>The stack is used up.</summary>
    public const uint StackOverflow = 0xC00000FD;

    /// <summary>Gets the exception code (an NTSTATUS value such as <see cref="AccessViolation"/>).</summary>
    public uint Code { get; } = code;

    /// <summary>Gets the additional parameters (ExceptionInformation of the EXCEPTION_RECORD).</summary>
    public uint[] Info { get; } = info;
}
