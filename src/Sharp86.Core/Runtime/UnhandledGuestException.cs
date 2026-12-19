namespace Sharp86.Runtime;

/// <summary>A guest exception that no handler took; it ends the program.</summary>
/// <param name="message">Description for the log.</param>
/// <param name="code">Exception code (NTSTATUS).</param>
public sealed class UnhandledGuestException(string message, uint code) : Exception(message)
{
    /// <summary>Gets the exception code (NTSTATUS), which becomes the exit code.</summary>
    public uint Code { get; } = code;
}
