namespace Sharp86.Runtime;

/// <summary>Object behind a mutex handle.</summary>
public sealed class MutexObject
{
    /// <summary>How many times the mutex is held.</summary>
    public int Count;

    /// <summary>Name of the mutex; null = unnamed.</summary>
    public string? Name;
}
