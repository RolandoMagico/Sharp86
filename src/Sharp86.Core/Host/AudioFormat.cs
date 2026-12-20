namespace Sharp86.Host;

/// <summary>PCM format of an audio stream (integer PCM, or 32-bit IEEE float).</summary>
/// <param name="SampleRate">Samples per second and channel.</param>
/// <param name="Channels">Number of channels.</param>
/// <param name="BitsPerSample">Size of a sample in bits.</param>
/// <param name="IsFloat">The samples are floating-point numbers.</param>
public readonly record struct AudioFormat(int SampleRate, int Channels, int BitsPerSample, bool IsFloat = false)
{
    /// <summary>Gets the size of one frame (one sample per channel) in bytes.</summary>
    public int BlockAlign => this.Channels * this.BitsPerSample / 8;

    /// <summary>Gets the number of bytes per second of sound.</summary>
    public int BytesPerSecond => this.SampleRate * this.BlockAlign;

    /// <summary>Formats the format as text, e.g. "44100 Hz, 16 bit, 2 ch".</summary>
    /// <returns>The text.</returns>
    public override string ToString() => $"{this.SampleRate} Hz, {this.BitsPerSample} bit{(this.IsFloat ? " float" : string.Empty)}, {this.Channels} ch";
}
