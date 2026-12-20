using System.Collections.Concurrent;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Shared state between the emulator thread (frames in, input out) and the window thread (frames out, input in).
/// </summary>
public sealed class MonoGameDisplay : IHostDisplay
{
    /// <summary>Set when the first frame arrives (the main thread then opens the window).</summary>
    public readonly ManualResetEventSlim FrameArrived = new();

    /// <summary>Frames can be shown; cleared if the window cannot be opened.</summary>
    public volatile bool Available = true;

    /// <summary>Fullscreen requested by the program (read by the window thread).</summary>
    public volatile bool WantFullscreen;

    /// <summary>Relative mouse mode requested by the program (read by the window thread).</summary>
    public volatile bool WantRelativeMouse;

    private readonly object @lock = new();
    private readonly ConcurrentQueue<InputEvent> input = new();
    private uint[] frame = []; // latest frame
    private uint[] spare = []; // buffer the next frame is converted into
    private int width;
    private int height;
    private int version;
    private string title = string.Empty;

    bool IHostDisplay.Available => this.Available;

    /// <summary>Gets or initializes the size of the display the window will open on (queried from SDL before the window exists).</summary>
    public (int Width, int Height)? DesktopSize { get; init; }

    /// <summary>Gets the icon for the window (0xAARRGGBB), or null if the program has none.</summary>
    public (uint[] Pixels, int Width, int Height)? Icon { get; private set; }

    /// <inheritdoc/>
    public bool HasInput => !this.input.IsEmpty;

    /// <inheritdoc/>
    public void Present(ReadOnlySpan<uint> argb, int width, int height, string title)
    {
        int n = width * height;
        if (this.spare.Length != n)
        {
            this.spare = new uint[n];
        }

        SwapRedBlue(argb[..n], this.spare); // outside the lock: the window thread never holds spare
        lock (this.@lock)
        {
            (this.frame, this.spare) = (this.spare, this.frame);
            this.width = width;
            this.height = height;
            this.title = title;
            this.version++;
        }

        this.FrameArrived.Set();
    }

    /// <summary>
    /// Hands out the latest frame if it is newer than <paramref name="version"/>, in exchange for the caller's previous
    /// buffer (no copy).
    /// </summary>
    /// <param name="version">Number of the caller's frame; receives the number of the new one.</param>
    /// <param name="buffer">The caller's buffer; exchanged for the pixels of the new frame.</param>
    /// <param name="width">Receives the width of the latest frame in pixels.</param>
    /// <param name="height">Receives the height of the latest frame in pixels.</param>
    /// <param name="title">Receives the title for the window.</param>
    /// <returns>True if there was a newer frame.</returns>
    public bool TryTakeFrame(ref int version, ref uint[] buffer, out int width, out int height, out string title)
    {
        lock (this.@lock)
        {
            width = this.width;
            height = this.height;
            title = this.title;
            if (this.version == version || this.width == 0)
            {
                return false;
            }

            (buffer, this.frame) = (this.frame, buffer);
            version = this.version;
            return true;
        }
    }

    /// <inheritdoc/>
    public void SetIcon(uint[] argb, int width, int height) => this.Icon = (argb, width, height);

    /// <inheritdoc/>
    public void SetFullscreen(bool fullscreen) => this.WantFullscreen = fullscreen;

    /// <inheritdoc/>
    public void SetRelativeMouse(bool relative) => this.WantRelativeMouse = relative;

    /// <summary>Queues an input event for the emulator (called by the window thread).</summary>
    /// <param name="e">The event.</param>
    public void Enqueue(InputEvent e) => this.input.Enqueue(e);

    /// <inheritdoc/>
    public bool TryGetInput(out InputEvent e) => this.input.TryDequeue(out e);

    /// <summary>
    /// 0xAARRGGBB (Windows: B,G,R,A in memory) -> R,G,B,A (MonoGame Color). The alpha byte is ignored when drawing.
    /// Uses byte shuffles (SSSE3 / ARM64 TBL) for 16 bytes at a time.
    /// </summary>
    private static void SwapRedBlue(ReadOnlySpan<uint> src, uint[] dst)
    {
        var s = System.Runtime.InteropServices.MemoryMarshal.AsBytes(src);
        var d = System.Runtime.InteropServices.MemoryMarshal.AsBytes(dst.AsSpan());
        int i = 0;
        if (System.Runtime.Intrinsics.Vector128.IsHardwareAccelerated)
        {
            var mask = System.Runtime.Intrinsics.Vector128.Create((byte)2, 1, 0, 3, 6, 5, 4, 7, 10, 9, 8, 11, 14, 13, 12, 15);
            for (; i + 16 <= s.Length; i += 16)
            {
                System.Runtime.Intrinsics.Vector128.CopyTo(System.Runtime.Intrinsics.Vector128.Shuffle(System.Runtime.Intrinsics.Vector128.Create(s.Slice(i, 16)), mask), d.Slice(i, 16));
            }
        }

        for (; i < s.Length; i += 4)
        {
            d[i] = s[i + 2];
            d[i + 1] = s[i + 1];
            d[i + 2] = s[i];
            d[i + 3] = s[i + 3];
        }
    }
}
