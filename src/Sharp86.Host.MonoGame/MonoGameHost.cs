namespace Sharp86.Host.MonoGame;

/// <summary>
/// Host backend with a MonoGame window. The emulator runs on a worker thread; the window (which macOS requires on
/// the main thread) opens only when the program presents its first frame, so console programs never get one.
/// </summary>
public sealed class MonoGameHost : IHost
{
    private readonly MonoGameDisplay display;
    private readonly ManualResetEventSlim finished = new();

    private readonly bool windowed;

    /// <summary>Initializes a new instance of the <see cref="MonoGameHost"/> class.</summary>
    /// <param name="sound">Play sound.</param>
    /// <param name="windowed">Stay in a window even when the program asks for fullscreen (Alt+Enter still toggles).</param>
    public MonoGameHost(bool sound, bool windowed = false)
    {
        this.Audio = sound ? new MonoGameAudio() : new HeadlessAudio(false);
        this.windowed = windowed;
        this.display = new MonoGameDisplay { DesktopSize = SdlDisplay.DesktopSize() };
    }

    /// <inheritdoc/>
    public string Name => "MonoGame (DesktopGL)";

    /// <inheritdoc/>
    public IHostAudio Audio { get; }

    /// <inheritdoc/>
    public IHostDisplay Display => this.display;

    /// <summary>Runs <paramref name="emulator"/> on a worker thread and the window loop on the calling (main) thread.</summary>
    /// <param name="emulator">Runs the program and returns its exit code.</param>
    /// <returns>Exit code of the emulator; 0 if it had to be terminated after its window was closed.</returns>
    public int Run(Func<int> emulator)
    {
        int code = 0;
        Exception? failure = null;
        var thread = new Thread(
            () =>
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
                    this.finished.Set();
                }
            },
            256 * 1024 * 1024)
        { Name = "Sharp86 emulator", IsBackground = true };
        thread.Start();

        // wait until the program shows something or ends
        WaitHandle.WaitAny([this.display.FrameArrived.WaitHandle, this.finished.WaitHandle]);
        if (!this.finished.IsSet)
        {
            try
            {
                using var game = new Sharp86Game(this.display, this.finished, this.windowed);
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
                this.display.Available = false;
            }

            if (!this.finished.IsSet)
            {
                // window closed by the user: the program got WM_CLOSE; give it a moment to end
                this.display.Enqueue(new InputEvent(InputKind.Close));
                if (!this.finished.Wait(this.display.Available ? 6000 : Timeout.Infinite))
                {
                    Console.Error.WriteLine("sharp86: the program did not end after its window was closed – terminating it.");
                    return 0;
                }
            }
        }

        this.finished.Wait();
        if (failure != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return code;
    }
}
