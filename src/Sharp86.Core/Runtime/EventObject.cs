namespace Sharp86.Runtime;

/// <summary>Object behind an event handle.</summary>
public sealed class EventObject
{
    /// <summary>The event is signaled.</summary>
    public bool Signaled;

    /// <summary>The event stays signaled until it is reset; otherwise one wait resets it.</summary>
    public bool ManualReset;

    /// <summary>Name of the event; null = unnamed.</summary>
    public string? Name;
}
