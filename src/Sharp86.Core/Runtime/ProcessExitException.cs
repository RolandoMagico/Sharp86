namespace Sharp86.Runtime;

/// <summary>Ends the program (ExitProcess); thrown by the API function and caught by <see cref="Emulator.Run"/>.</summary>
/// <param name="code">Exit code of the program.</param>
public sealed class ProcessExitException(int code) : Exception($"ExitProcess({code})")
{
    /// <summary>Gets the exit code.</summary>
    public int Code { get; } = code;
}
