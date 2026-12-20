namespace Sharp86.Host;

/// <summary>
/// Default backend without any dependencies.
/// Streams are consumed in real time but not audible (so programs that wait for WOM_DONE keep
/// their timing). PlaySound is played on macOS with the built-in "afplay" tool, unless disabled.
/// </summary>
/// <param name="sound">Play PlaySound sounds (macOS only).</param>
public sealed class HeadlessHost(bool sound = true) : IHost
{
    /// <inheritdoc/>
    public string Name => "headless" + (sound && OperatingSystem.IsMacOS() ? " (PlaySound via afplay)" : string.Empty);

    /// <inheritdoc/>
    public IHostAudio Audio { get; } = new HeadlessAudio(sound && OperatingSystem.IsMacOS());

    /// <inheritdoc/>
    public IHostDisplay Display => NullDisplay.Instance;
}
