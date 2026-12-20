namespace Sharp86.Host.MonoGame;

/// <summary>
/// A PCM stream played through OpenAL (converted to 16 bit, mono or stereo). It is used by the emulator thread only
/// and does not depend on the window.
/// </summary>
internal sealed class MonoGameStream : IAudioStream
{
    private readonly TimedNullStream timing;
    private readonly int outChannels;
    private readonly uint source;
    private readonly Queue<uint> queued = new();
    private readonly Stack<uint> free = new();
    private bool paused;
    private bool disposed;
    private (float Left, float Right) volume = (1, 1);

    /// <summary>Initializes a new instance of the <see cref="MonoGameStream"/> class for the given format.</summary>
    /// <param name="format">PCM format of the stream.</param>
    public MonoGameStream(AudioFormat format)
    {
        this.Format = format;
        this.timing = new TimedNullStream(format);
        this.outChannels = format.Channels >= 2 ? 2 : 1;
        using var al = OpenAl.Enter();
        this.source = OpenAl.CreateSource();
        if (this.source == 0)
        {
            throw new InvalidOperationException("OpenAL has no free source.");
        }
    }

    /// <inheritdoc/>
    public AudioFormat Format { get; }

    /// <inheritdoc/>
    public long SubmittedBytes => this.timing.SubmittedBytes;

    /// <inheritdoc/>
    public long PlayedBytes => this.timing.PlayedBytes;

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
            if (this.disposed)
            {
                return;
            }

            float max = Math.Max(value.Left, value.Right);
            float pan = max <= 0 ? 0 : Math.Clamp((value.Right - value.Left) / max, -1f, 1f);
            using var al = OpenAl.Enter();
            OpenAl.Set(this.source, OpenAl.Gain, Math.Clamp(max, 0f, 1f));

            // on a circle around the listener: -1 = left, 0 = in front, 1 = right (only mono sources have a position)
            OpenAl.Set(this.source, OpenAl.Position, MathF.Sin(pan * MathF.PI / 2), 0, -MathF.Cos(pan * MathF.PI / 2));
        }
    }

    /// <inheritdoc/>
    public void Submit(ReadOnlySpan<byte> pcm)
    {
        this.timing.Submit(pcm);
        byte[] data = this.Convert(pcm);
        if (data.Length == 0 || this.disposed)
        {
            return;
        }

        using var al = OpenAl.Enter();
        this.Recycle();
        uint buffer = this.free.Count > 0 ? this.free.Pop() : OpenAl.CreateBuffer();
        if (buffer == 0)
        {
            return;
        }

        if (!OpenAl.Queue(this.source, buffer, this.outChannels == 2 ? OpenAl.FormatStereo16 : OpenAl.FormatMono16, data, this.Format.SampleRate))
        {
            this.free.Push(buffer);
            return;
        }

        this.queued.Enqueue(buffer);
        if (!this.paused && OpenAl.Get(this.source, OpenAl.SourceState) != OpenAl.Playing)
        {
            OpenAl.Play(this.source);
        }
    }

    /// <inheritdoc/>
    public void Pause()
    {
        this.paused = true;
        this.timing.Pause();
        if (!this.disposed)
        {
            using var al = OpenAl.Enter();
            OpenAl.Pause(this.source);
        }
    }

    /// <inheritdoc/>
    public void Resume()
    {
        this.paused = false;
        this.timing.Resume();
        if (this.disposed)
        {
            return;
        }

        using var al = OpenAl.Enter();
        this.Recycle();
        if (this.queued.Count > 0 && OpenAl.Get(this.source, OpenAl.SourceState) != OpenAl.Playing)
        {
            OpenAl.Play(this.source);
        }
    }

    /// <inheritdoc/>
    public void Reset()
    {
        this.timing.Reset();
        if (!this.disposed)
        {
            using var al = OpenAl.Enter();
            this.Clear();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (this.disposed)
        {
            return;
        }

        this.disposed = true;
        using var al = OpenAl.Enter();
        this.Clear();
        OpenAl.DeleteSource(this.source);
        while (this.free.Count > 0)
        {
            OpenAl.DeleteBuffer(this.free.Pop());
        }

        this.timing.Dispose();
    }

    /// <summary>Makes the buffers that have been played available again.</summary>
    private void Recycle()
    {
        while (this.queued.Count > 0 && OpenAl.Unqueue(this.source) != 0)
        {
            this.free.Push(this.queued.Dequeue());
        }
    }

    /// <summary>Stops the source and takes all buffers out of its queue.</summary>
    private void Clear()
    {
        OpenAl.Stop(this.source);
        OpenAl.Set(this.source, OpenAl.Buffer, 0);
        while (this.queued.Count > 0)
        {
            this.free.Push(this.queued.Dequeue());
        }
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
