namespace Sharp86.Host;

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
