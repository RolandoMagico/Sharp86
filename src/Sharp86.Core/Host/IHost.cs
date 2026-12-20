namespace Sharp86.Host;

/// <summary>
/// Connection of the emulator to the machine it runs on: audio, display and input.
/// The DLL projects (Sharp86.Winmm, …) only talk to these interfaces, so the backend can be
/// swapped: <see cref="HeadlessHost"/> needs no dependencies, a MonoGame or SDL backend can live
/// in its own project (e.g. Sharp86.Host.MonoGame).
/// </summary>
public interface IHost
{
    /// <summary>Gets the human-readable name of the backend (shown with --trace).</summary>
    string Name { get; }

    /// <summary>Gets the sound output.</summary>
    IHostAudio Audio { get; }

    /// <summary>Gets the display and the input devices.</summary>
    IHostDisplay Display { get; }
}
