using System.Diagnostics;

namespace Sharp86.Host;

/// <summary>
/// Default backend without any dependencies.
/// Streams are consumed in real time but not audible (so programs that wait for WOM_DONE keep
/// their timing). PlaySound is played on macOS with the built-in "afplay" tool, unless disabled.
/// </summary>
public sealed class HeadlessHost(bool sound = true) : IHost
{
    public string Name => "headless" + (sound && OperatingSystem.IsMacOS() ? " (PlaySound via afplay)" : "");
    public IHostAudio Audio { get; } = new HeadlessAudio(sound && OperatingSystem.IsMacOS());
    public IHostDisplay Display => NullDisplay.Instance;
}

/// <summary>Audio without a device: silent real-time streams; PlaySound via macOS "afplay" (if enabled).</summary>
public sealed class HeadlessAudio(bool useAfplay) : IHostAudio
{
    Process? _current;
    CancellationTokenSource? _loop;
    readonly object _lock = new();

    public bool HasOutputDevice => true;

    public IAudioStream? OpenStream(AudioFormat format) => new TimedNullStream(format);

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
            _ => "",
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

    bool PlayFile(string file, bool loop, bool wait, bool deleteAfterwards)
    {
        this.StopSound();
        var cts = new CancellationTokenSource();
        lock (this._lock)
        {
            this._loop = cts;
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
                lock (this._lock)
                {
                    this._current = p;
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

    public void StopSound()
    {
        lock (this._lock)
        {
            this._loop?.Cancel();
            try
            {
                if (this._current is { HasExited: false })
                {
                    this._current.Kill();
                }
            }
            catch { }
            this._current = null;
        }
    }
}

/// <summary>Silent stream that consumes its data in real time.</summary>
public sealed class TimedNullStream(AudioFormat format) : IAudioStream
{
    readonly Stopwatch _clock = new();
    long _submitted;
    long _playedBase;
    bool _paused;

    public AudioFormat Format { get; } = format;
    public (float Left, float Right) Volume { get; set; } = (1, 1);
    public long SubmittedBytes => this._submitted;

    public long PlayedBytes
    {
        get
        {
            if (!this._clock.IsRunning)
            {
                return this._playedBase;
            }

            long played = this._playedBase + (long)(this._clock.Elapsed.TotalSeconds * this.Format.BytesPerSecond);
            if (played < this._submitted)
            {
                return played;
            }
            // Underrun: everything has been played, the clock stops until new data arrives
            this._clock.Reset();
            this._playedBase = this._submitted;
            return this._submitted;
        }
    }

    public void Submit(ReadOnlySpan<byte> pcm)
    {
        long now = this.PlayedBytes;
        this._submitted += pcm.Length;
        if (!this._clock.IsRunning && !this._paused)
        {
            this._playedBase = now;
            this._clock.Restart();
        }
    }

    public void Pause()
    {
        this._playedBase = this.PlayedBytes;
        this._clock.Reset();
        this._paused = true;
    }

    public void Resume()
    {
        this._paused = false;
        if (this._submitted > this._playedBase)
        {
            this._clock.Restart();
        }
    }

    public void Reset()
    {
        this._clock.Reset();
        this._playedBase = this._submitted;
    }

    public void Dispose() => this._clock.Stop();
}
