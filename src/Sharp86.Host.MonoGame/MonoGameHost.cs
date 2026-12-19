namespace Sharp86.Host.MonoGame;

/// <summary>
/// Host backend with a MonoGame window. The emulator runs on a worker thread; the window (which macOS requires on
/// the main thread) opens only when the program presents its first frame, so console programs never get one.
/// </summary>
public sealed class MonoGameHost : IHost
{
    readonly MonoGameDisplay _display;
    readonly ManualResetEventSlim _finished = new();

    readonly bool _windowed;

    /// <param name="sound">play sound</param>
    /// <param name="windowed">stay in a window even when the program asks for fullscreen (Alt+Enter still toggles)</param>
    public MonoGameHost(bool sound, bool windowed = false)
    {
        this.Audio = sound ? new MonoGameAudio() : new HeadlessAudio(false);
        this._windowed = windowed;
        this._display = new MonoGameDisplay { DesktopSize = SdlDisplay.DesktopSize() };
    }

    public string Name => "MonoGame (DesktopGL)";
    public IHostAudio Audio { get; }
    public IHostDisplay Display => this._display;

    /// <summary>
    /// Runs <paramref name="emulator"/> on a worker thread and the window loop on the calling (main) thread.
    /// Returns the emulator's exit code.
    /// </summary>
    public int Run(Func<int> emulator)
    {
        int code = 0;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                code = emulator();
            }
            catch (Exception ex)
            {
                failure = ex;
                code = 1;
            }
            finally
            {
                this._finished.Set();
            }
        }, 256 * 1024 * 1024)
        { Name = "Sharp86 emulator", IsBackground = true };
        thread.Start();

        // wait until the program shows something or ends
        WaitHandle.WaitAny([this._display.FrameArrived.WaitHandle, this._finished.WaitHandle]);
        if (!this._finished.IsSet)
        {
            try
            {
                using var game = new Sharp86Game(this._display, this._finished, this._windowed);
                MonoGameAudio.GameLoopRunning = true;
                try
                {
                    game.Run();
                }
                finally
                {
                    MonoGameAudio.GameLoopRunning = false;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"sharp86: the window could not be opened ({ex.Message}) – continuing without display.");
                this._display.Available = false;
            }
            if (!this._finished.IsSet)
            {
                // window closed by the user: the program got WM_CLOSE; give it a moment to end
                this._display.Enqueue(new InputEvent(InputKind.Close));
                if (!this._finished.Wait(this._display.Available ? 6000 : Timeout.Infinite))
                {
                    Console.Error.WriteLine("sharp86: the program did not end after its window was closed – terminating it.");
                    return 0;
                }
            }
        }
        this._finished.Wait();
        if (failure != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return code;
    }
}
