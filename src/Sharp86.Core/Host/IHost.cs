namespace Sharp86.Host;

/// <summary>Kind of an input event coming from the host window.</summary>
public enum InputKind
{
    /// <summary>A key was pressed (repeated while it is held).</summary>
    KeyDown,

    /// <summary>A key was released.</summary>
    KeyUp,

    /// <summary>A character was typed.</summary>
    Char,

    /// <summary>The mouse was moved.</summary>
    MouseMove,

    /// <summary>A mouse button was pressed.</summary>
    MouseDown,

    /// <summary>A mouse button was released.</summary>
    MouseUp,

    /// <summary>The mouse wheel was turned.</summary>
    Wheel,

    /// <summary>The user closed the window.</summary>
    Close,
}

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

/// <summary>
/// Display and input. The emulator presents frames (32-bit 0xAARRGGBB, top-down; the alpha byte is ignored) from its own thread; the host shows
/// the latest one and queues input events, which the emulator turns into window messages.
/// </summary>
public interface IHostDisplay
{
    /// <summary>Gets a value indicating whether frames can be shown and input can arrive (false for headless runs).</summary>
    bool Available { get; }

    /// <summary>Gets a value indicating whether input events are waiting.</summary>
    bool HasInput { get; }

    /// <summary>Gets the size of the host's display (used as the native resolution of the virtual monitor), if known.</summary>
    (int Width, int Height)? DesktopSize => null;

    /// <summary>Shows a frame. The host copies the pixels; it may skip frames.</summary>
    /// <param name="argb">The pixels, row by row from the top.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="title">Title for the window.</param>
    void Present(ReadOnlySpan<uint> argb, int width, int height, string title);

    /// <summary>Takes the oldest waiting input event.</summary>
    /// <param name="e">Receives the event.</param>
    /// <returns>False if no event is waiting.</returns>
    bool TryGetInput(out InputEvent e);

    /// <summary>
    /// Fullscreen request of the program (DirectDraw exclusive mode). The host may ignore it (window mode chosen by
    /// the user).
    /// </summary>
    /// <param name="fullscreen">The program wants fullscreen; false = back to a window.</param>
    void SetFullscreen(bool fullscreen)
    {
    }

    /// <summary>
    /// Relative mouse mode: the program hides the cursor and re-centers it with SetCursorPos after every move (games
    /// steering with the mouse). The host then hides its cursor, keeps it inside the window and reports movements
    /// (<see cref="InputEvent.DX"/>, <see cref="InputEvent.DY"/>) instead of positions.
    /// </summary>
    /// <param name="relative">Switch relative mouse mode on or off.</param>
    void SetRelativeMouse(bool relative)
    {
    }
}

/// <summary>Sound output of the host.</summary>
public interface IHostAudio
{
    /// <summary>Gets a value indicating whether the backend offers a wave output device.</summary>
    bool HasOutputDevice { get; }

    /// <summary>Opens a streaming output (used by waveOut*, later DirectSound).</summary>
    /// <param name="format">PCM format of the data.</param>
    /// <returns>The stream, or null if the format is not supported.</returns>
    IAudioStream? OpenStream(AudioFormat format);

    /// <summary>Plays a complete RIFF/WAVE image (PlaySound).</summary>
    /// <param name="wav">Content of the WAV file.</param>
    /// <param name="loop">Repeat the sound until it is stopped.</param>
    /// <param name="wait">Return only after the sound has ended (ignored for a repeated sound).</param>
    /// <returns>False if the sound cannot be played.</returns>
    bool PlayWave(byte[] wav, bool loop, bool wait);

    /// <summary>Plays a Windows system sound alias such as "SystemAsterisk" (PlaySound with SND_ALIAS).</summary>
    /// <param name="alias">Name of the system sound.</param>
    /// <param name="wait">Return only after the sound has ended.</param>
    /// <returns>False if the sound is unknown or cannot be played.</returns>
    bool PlaySystemSound(string alias, bool wait);

    /// <summary>Stops the sound started with PlayWave/PlaySystemSound.</summary>
    void StopSound();
}

/// <summary>
/// A PCM stream. The emulator submits blocks and polls <see cref="PlayedBytes"/> to find out which
/// blocks the device has consumed (this drives WOM_DONE notifications and waveOutGetPosition).
/// </summary>
public interface IAudioStream : IDisposable
{
    /// <summary>Gets the PCM format of the submitted data.</summary>
    AudioFormat Format { get; }

    /// <summary>Gets the total number of bytes submitted so far.</summary>
    long SubmittedBytes { get; }

    /// <summary>Gets the number of bytes the device has consumed so far (never more than <see cref="SubmittedBytes"/>).</summary>
    long PlayedBytes { get; }

    /// <summary>Gets or sets the volume 0.0 … 1.0 per channel (left, right).</summary>
    (float Left, float Right) Volume { get; set; }

    /// <summary>Queues PCM data for playback.</summary>
    /// <param name="pcm">The data in the format of the stream.</param>
    void Submit(ReadOnlySpan<byte> pcm);

    /// <summary>Stops playback; queued data is kept.</summary>
    void Pause();

    /// <summary>Continues playback after <see cref="Pause"/>.</summary>
    void Resume();

    /// <summary>Discards everything still queued; PlayedBytes jumps to SubmittedBytes.</summary>
    void Reset();
}

/// <summary>
/// An input event. Keys use Windows virtual-key codes (<paramref name="Code"/>); mouse events carry the position in
/// pixels of the last presented frame (<paramref name="X"/>, <paramref name="Y"/>), the button (0 left, 1 right,
/// 2 middle) or the wheel delta (120 per notch) in <paramref name="Code"/>. <paramref name="DX"/>/<paramref name="DY"/>
/// are the movement since the last event in frame pixels (used in relative mouse mode).
/// </summary>
/// <param name="Kind">What happened.</param>
/// <param name="Code">Virtual-key code, mouse button or wheel delta.</param>
/// <param name="X">Horizontal mouse position in frame pixels.</param>
/// <param name="Y">Vertical mouse position in frame pixels.</param>
/// <param name="Char">Typed character (<see cref="InputKind.Char"/>).</param>
/// <param name="DX">Horizontal mouse movement in frame pixels.</param>
/// <param name="DY">Vertical mouse movement in frame pixels.</param>
public readonly record struct InputEvent(InputKind Kind, int Code = 0, int X = 0, int Y = 0, char Char = '\0', int DX = 0, int DY = 0);

/// <summary>PCM format of an audio stream (integer PCM, or 32-bit IEEE float).</summary>
/// <param name="SampleRate">Samples per second and channel.</param>
/// <param name="Channels">Number of channels.</param>
/// <param name="BitsPerSample">Size of a sample in bits.</param>
/// <param name="IsFloat">The samples are floating-point numbers.</param>
public readonly record struct AudioFormat(int SampleRate, int Channels, int BitsPerSample, bool IsFloat = false)
{
    /// <summary>Gets the size of one frame (one sample per channel) in bytes.</summary>
    public int BlockAlign => this.Channels * this.BitsPerSample / 8;

    /// <summary>Gets the number of bytes per second of sound.</summary>
    public int BytesPerSecond => this.SampleRate * this.BlockAlign;

    /// <summary>Formats the format as text, e.g. "44100 Hz, 16 bit, 2 ch".</summary>
    /// <returns>The text.</returns>
    public override string ToString() => $"{this.SampleRate} Hz, {this.BitsPerSample} bit{(this.IsFloat ? " float" : string.Empty)}, {this.Channels} ch";
}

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
