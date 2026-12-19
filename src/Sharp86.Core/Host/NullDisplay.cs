namespace Sharp86.Host;

/// <summary>Display of headless runs: frames are dropped, there is no input.</summary>
public sealed class NullDisplay : IHostDisplay
{
    /// <summary>The only instance.</summary>
    public static readonly NullDisplay Instance = new();

    /// <inheritdoc/>
    public bool Available => false;

    /// <inheritdoc/>
    public bool HasInput => false;

    /// <inheritdoc/>
    public void Present(ReadOnlySpan<uint> argb, int width, int height, string title)
    {
    }

    /// <inheritdoc/>
    public bool TryGetInput(out InputEvent e)
    {
        e = default;
        return false;
    }
}
