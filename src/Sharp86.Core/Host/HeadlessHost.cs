using System.Diagnostics;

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

/// <summary>Audio without a device: silent real-time streams; PlaySound via macOS "afplay" (if enabled).</summary>
/// <param name="useAfplay">Play sounds with "afplay"; otherwise they are silent.</param>
public sealed class HeadlessAudio(bool useAfplay) : IHostAudio
{
    private Process? current;
    private CancellationTokenSource? loop;
    private readonly object @lock = new();

    /// <inheritdoc/>
    public bool HasOutputDevice => true;

    /// <inheritdoc/>
    public IAudioStream? OpenStream(AudioFormat format) => new TimedNullStream(format);

    /// <inheritdoc/>
    public bool PlayWave(byte[] wav, bool loop, bool wait)
    {
        if (wav.Length < 12 || wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F')
        {
            return false;
        }

        if (!useAfplay)
        {
            return true;
        }

        string file = Path.Combine(Path.GetTempPath(), $"sharp86-sound-{Environment.ProcessId}-{Guid.NewGuid():N}.wav");
        File.WriteAllBytes(file, wav);
        return this.PlayFile(file, loop, wait, deleteAfterwards: true);
    }

    /// <inheritdoc/>
    public bool PlaySystemSound(string alias, bool wait)
    {
        string name = alias.ToLowerInvariant() switch
        {
            "systemhand" or "systemcriticalstop" => "Basso",
            "systemexclamation" => "Funk",
            "systemquestion" => "Purr",
            "systemasterisk" => "Glass",
            "systemstart" or "systemexit" => "Hero",
            ".default" or "systemdefault" or "" => "Tink",
            _ => string.Empty,
        };
        if (name.Length == 0)
        {
            return false;
        }

        if (!useAfplay)
        {
            return true;
        }

        string file = $"/System/Library/Sounds/{name}.aiff";
        return File.Exists(file) && this.PlayFile(file, false, wait, deleteAfterwards: false);
    }

    /// <inheritdoc/>
    public void StopSound()
    {
        lock (this.@lock)
        {
            this.loop?.Cancel();
            try
            {
                if (this.current is { HasExited: false })
                {
                    this.current.Kill();
                }
            }
            catch { }
            this.current = null;
        }
    }

    private bool PlayFile(string file, bool loop, bool wait, bool deleteAfterwards)
    {
        this.StopSound();
        var cts = new CancellationTokenSource();
        lock (this.@lock)
        {
            this.loop = cts;
        }

        void Cleanup()
        {
            if (deleteAfterwards)
            {
                try
                {
                    File.Delete(file);
                }
                catch { }
            }
        }

        Process? Start()
        {
            try
            {
                var psi = new ProcessStartInfo("afplay") { UseShellExecute = false, RedirectStandardError = true };
                psi.ArgumentList.Add(file);
                var p = Process.Start(psi);
                lock (this.@lock)
                {
                    this.current = p;
                }

                return p;
            }
            catch
            {
                return null;
            }
        }

        if (wait && !loop)
        {
            using var p = Start();
            p?.WaitForExit();
            Cleanup();
            return p != null;
        }

        var first = Start();
        if (first == null)
        {
            Cleanup();
            return false;
        }

        Task.Run(() =>
        {
            var p = first;
            while (p != null)
            {
                p.WaitForExit();
                p.Dispose();
                if (!loop || cts.IsCancellationRequested)
                {
                    break;
                }

                p = Start();
            }

            Cleanup();
        });
        return true;
    }
}

/// <summary>Silent stream that consumes its data in real time.</summary>
/// <param name="format">PCM format of the stream.</param>
public sealed class TimedNullStream(AudioFormat format) : IAudioStream
{
    private readonly Stopwatch clock = new();
    private long submitted;
    private long playedBase;
    private bool paused;

    /// <inheritdoc/>
    public AudioFormat Format { get; } = format;

    /// <inheritdoc/>
    public (float Left, float Right) Volume { get; set; } = (1, 1);

    /// <inheritdoc/>
    public long SubmittedBytes => this.submitted;

    /// <inheritdoc/>
    public long PlayedBytes
    {
        get
        {
            if (!this.clock.IsRunning)
            {
                return this.playedBase;
            }

            long played = this.playedBase + (long)(this.clock.Elapsed.TotalSeconds * this.Format.BytesPerSecond);
            if (played < this.submitted)
            {
                return played;
            }

            // Underrun: everything has been played, the clock stops until new data arrives
            this.clock.Reset();
            this.playedBase = this.submitted;
            return this.submitted;
        }
    }

    /// <inheritdoc/>
    public void Submit(ReadOnlySpan<byte> pcm)
    {
        long now = this.PlayedBytes;
        this.submitted += pcm.Length;
        if (!this.clock.IsRunning && !this.paused)
        {
            this.playedBase = now;
            this.clock.Restart();
        }
    }

    /// <inheritdoc/>
    public void Pause()
    {
        this.playedBase = this.PlayedBytes;
        this.clock.Reset();
        this.paused = true;
    }

    /// <inheritdoc/>
    public void Resume()
    {
        this.paused = false;
        if (this.submitted > this.playedBase)
        {
            this.clock.Restart();
        }
    }

    /// <inheritdoc/>
    public void Reset()
    {
        this.clock.Reset();
        this.playedBase = this.submitted;
    }

    /// <inheritdoc/>
    public void Dispose() => this.clock.Stop();
}
