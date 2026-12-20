namespace Sharp86.Host;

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

    /// <summary>Sets the icon of the window; called before the first frame, and only if the program has an icon.</summary>
    /// <param name="argb">The pixels (0xAARRGGBB, alpha 0 = transparent), row by row from the top.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    void SetIcon(uint[] argb, int width, int height)
    {
    }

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
