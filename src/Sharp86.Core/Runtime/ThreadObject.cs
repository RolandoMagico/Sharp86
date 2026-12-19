namespace Sharp86.Runtime;

/// <summary>Object behind a thread handle.</summary>
public sealed class ThreadObject
{
    /// <summary>Thread ID.</summary>
    public uint Id;

    /// <summary>Exit code; 259 (STILL_ACTIVE) while the thread runs.</summary>
    public uint ExitCode = 259;

    /// <summary>The thread has ended.</summary>
    public bool Finished;
}
