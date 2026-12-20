using System.Diagnostics;

namespace Sharp86.Host;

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
