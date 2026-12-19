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
        return PlayFile(file, loop, wait, deleteAfterwards: true);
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
        return File.Exists(file) && PlayFile(file, false, wait, deleteAfterwards: false);
    }

    bool PlayFile(string file, bool loop, bool wait, bool deleteAfterwards)
    {
        StopSound();
        var cts = new CancellationTokenSource();
        lock (_lock)
        {
            _loop = cts;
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
                lock (_lock)
                {
                    _current = p;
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
        lock (_lock)
        {
            _loop?.Cancel();
            try
            {
                if (_current is { HasExited: false })
                {
                    _current.Kill();
                }
            }
            catch { }
            _current = null;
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
    public long SubmittedBytes => _submitted;

    public long PlayedBytes
    {
        get
        {
            if (!_clock.IsRunning)
            {
                return _playedBase;
            }

            long played = _playedBase + (long)(_clock.Elapsed.TotalSeconds * Format.BytesPerSecond);
            if (played < _submitted)
            {
                return played;
            }
            // Underrun: everything has been played, the clock stops until new data arrives
            _clock.Reset();
            _playedBase = _submitted;
            return _submitted;
        }
    }

    public void Submit(ReadOnlySpan<byte> pcm)
    {
        long now = PlayedBytes;
        _submitted += pcm.Length;
        if (!_clock.IsRunning && !_paused)
        {
            _playedBase = now;
            _clock.Restart();
        }
    }

    public void Pause()
    {
        _playedBase = PlayedBytes;
        _clock.Reset();
        _paused = true;
    }

    public void Resume()
    {
        _paused = false;
        if (_submitted > _playedBase)
        {
            _clock.Restart();
        }
    }

    public void Reset()
    {
        _clock.Reset();
        _playedBase = _submitted;
    }

    public void Dispose() => _clock.Stop();
}
