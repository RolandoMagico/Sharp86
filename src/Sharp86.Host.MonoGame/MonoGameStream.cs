using Microsoft.Xna.Framework.Audio;

namespace Sharp86.Host.MonoGame;

/// <summary>A PCM stream played through a DynamicSoundEffectInstance (converted to 16 bit, mono or stereo).</summary>
internal sealed class MonoGameStream : IAudioStream
{
    private readonly TimedNullStream timing;
    private readonly DynamicSoundEffectInstance instance;
    private readonly int outChannels;
    private bool paused;
    private (float Left, float Right) volume = (1, 1);

    /// <summary>Initializes a new instance of the <see cref="MonoGameStream"/> class for the given format.</summary>
    /// <param name="format">PCM format of the stream.</param>
    public MonoGameStream(AudioFormat format)
    {
        this.Format = format;
        this.timing = new TimedNullStream(format);
        this.outChannels = format.Channels >= 2 ? 2 : 1;
        this.instance = new DynamicSoundEffectInstance(format.SampleRate, this.outChannels == 2 ? AudioChannels.Stereo : AudioChannels.Mono);
    }

    /// <inheritdoc/>
    public AudioFormat Format { get; }

    /// <inheritdoc/>
    public long SubmittedBytes => this.timing.SubmittedBytes;

    /// <inheritdoc/>
    public long PlayedBytes
    {
        get
        {
            MonoGameAudio.Dispatch();
            return this.timing.PlayedBytes;
        }
    }

    /// <inheritdoc/>
    public (float Left, float Right) Volume
    {
        get
        {
            return this.volume;
        }

        set
        {
            this.volume = value;
            float max = Math.Max(value.Left, value.Right);
            this.instance.Volume = Math.Clamp(max, 0f, 1f);
            this.instance.Pan = max <= 0 ? 0 : Math.Clamp((value.Right - value.Left) / max, -1f, 1f);
        }
    }

    /// <inheritdoc/>
    public void Submit(ReadOnlySpan<byte> pcm)
    {
        this.timing.Submit(pcm);
        byte[] data = this.Convert(pcm);
        if (data.Length == 0)
        {
            return;
        }

        this.instance.SubmitBuffer(data);
        if (!this.paused && this.instance.State != SoundState.Playing)
        {
            this.instance.Play();
        }
    }

    /// <inheritdoc/>
    public void Pause()
    {
        this.paused = true;
        this.timing.Pause();
        this.instance.Pause();
    }

    /// <inheritdoc/>
    public void Resume()
    {
        this.paused = false;
        this.timing.Resume();
        if (this.instance.PendingBufferCount > 0)
        {
            this.instance.Resume();
        }
    }

    /// <inheritdoc/>
    public void Reset()
    {
        this.timing.Reset();
        this.instance.Stop();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.instance.Stop();
        this.instance.Dispose();
        this.timing.Dispose();
    }

    /// <summary>Converts any PCM format to 16-bit little-endian with one or two channels.</summary>
    private byte[] Convert(ReadOnlySpan<byte> pcm)
    {
        var f = this.Format;
        int frames = pcm.Length / f.BlockAlign;
        if (f.BitsPerSample == 16 && !f.IsFloat && f.Channels == this.outChannels)
        {
            return pcm[..(frames * f.BlockAlign)].ToArray();
        }

        var output = new byte[frames * this.outChannels * 2];
        int bytesPerSample = f.BitsPerSample / 8;
        for (int i = 0; i < frames; i++)
        {
            for (int ch = 0; ch < this.outChannels; ch++)
            {
                int o = (i * f.BlockAlign) + (ch * bytesPerSample);
                short s = f.IsFloat && bytesPerSample == 4
                    ? (short)Math.Clamp(BitConverter.ToSingle(pcm.Slice(o, 4)) * 32767f, -32768f, 32767f)
                    : bytesPerSample switch
                    {
                        1 => (short)((pcm[o] - 128) << 8),
                        2 => BitConverter.ToInt16(pcm.Slice(o, 2)),
                        3 => (short)(pcm[o + 1] | (pcm[o + 2] << 8)),
                        _ => (short)(pcm[o + 2] | (pcm[o + 3] << 8)),
                    };
                BitConverter.TryWriteBytes(output.AsSpan(((i * this.outChannels) + ch) * 2), s);
            }
        }

        return output;
    }
}
