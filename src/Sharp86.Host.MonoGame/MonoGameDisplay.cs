using System.Collections.Concurrent;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Shared state between the emulator thread (frames in, input out) and the window thread (frames out, input in).
/// </summary>
public sealed class MonoGameDisplay : IHostDisplay
{
    readonly object _lock = new();
    readonly ConcurrentQueue<InputEvent> _input = new();
    uint[] _frame = []; // latest frame
    uint[] _spare = []; // buffer the next frame is converted into
    int _width;
    int _height;
    int _version;
    string _title = "";

    public volatile bool Available = true;
    bool IHostDisplay.Available => this.Available;

    /// <summary>Set when the first frame arrives (the main thread then opens the window).</summary>
    public readonly ManualResetEventSlim FrameArrived = new();

    public void Present(ReadOnlySpan<uint> argb, int width, int height, string title)
    {
        int n = width * height;
        if (this._spare.Length != n)
        {
            this._spare = new uint[n];
        }

        SwapRedBlue(argb[..n], this._spare); // outside the lock: the window thread never holds _spare
        lock (this._lock)
        {
            (this._frame, this._spare) = (this._spare, this._frame);
            this._width = width;
            this._height = height;
            this._title = title;
            this._version++;
        }
        this.FrameArrived.Set();
    }

    /// <summary>
    /// 0xAARRGGBB (Windows: B,G,R,A in memory) -> R,G,B,A (MonoGame Color). The alpha byte is ignored when drawing.
    /// Uses byte shuffles (SSSE3 / ARM64 TBL) for 16 bytes at a time.
    /// </summary>
    static void SwapRedBlue(ReadOnlySpan<uint> src, uint[] dst)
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

    /// <summary>
    /// Hands out the latest frame if it is newer than <paramref name="version"/>, in exchange for the caller's previous
    /// buffer (no copy).
    /// </summary>
    public bool TryTakeFrame(ref int version, ref uint[] buffer, out int width, out int height, out string title)
    {
        lock (this._lock)
        {
            width = this._width;
            height = this._height;
            title = this._title;
            if (this._version == version || this._width == 0)
            {
                return false;
            }

            (buffer, this._frame) = (this._frame, buffer);
            version = this._version;
            return true;
        }
    }

    /// <summary>Fullscreen requested by the program (read by the window thread).</summary>
    public volatile bool WantFullscreen;
    /// <summary>Relative mouse mode requested by the program (read by the window thread).</summary>
    public volatile bool WantRelativeMouse;

    public void SetFullscreen(bool fullscreen) => this.WantFullscreen = fullscreen;

    /// <summary>Size of the display the window will open on (queried from SDL before the window exists).</summary>
    public (int Width, int Height)? DesktopSize { get; init; }
    public void SetRelativeMouse(bool relative) => this.WantRelativeMouse = relative;

    public void Enqueue(InputEvent e) => this._input.Enqueue(e);
    public bool HasInput => !this._input.IsEmpty;
    public bool TryGetInput(out InputEvent e) => this._input.TryDequeue(out e);
}
