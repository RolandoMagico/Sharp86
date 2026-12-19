namespace Sharp86.Runtime;

/// <summary>Object behind a semaphore handle.</summary>
public sealed class SemaphoreObject
{
    /// <summary>Current count.</summary>
    public int Count;

    /// <summary>Maximum count.</summary>
    public int Max;
}
