using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Sound output with MonoGame (OpenAL). Streams go to DynamicSoundEffectInstance as 16-bit PCM; their progress
/// (PlayedBytes, which drives WOM_DONE and DirectSound's play cursor) is measured in real time like the silent
/// stream, so timing stays stable. Without an audio device everything stays silent but keeps its timing.
/// </summary>
public sealed class MonoGameAudio : IHostAudio
{
    private readonly HeadlessAudio fallback = new(OperatingSystem.IsMacOS());
    private readonly bool available;
    private SoundEffectInstance? sound;
    private static readonly object DispatchLock = new();

    /// <summary>Set while the window runs (its game loop then updates MonoGame's audio buffers).</summary>
    internal static volatile bool GameLoopRunning;

    /// <summary>Initializes a new instance of the <see cref="MonoGameAudio"/> class and checks whether there is an audio device.</summary>
    public MonoGameAudio()
    {
        try
        {
            using var probe = new DynamicSoundEffectInstance(44100, AudioChannels.Stereo);
            this.available = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"sharp86: no audio output ({ex.GetType().Name}) – sound stays silent.");
        }
    }

    /// <inheritdoc/>
    public bool HasOutputDevice => true;

    /// <inheritdoc/>
    public IAudioStream? OpenStream(AudioFormat format)
    {
        if (!this.available || format.SampleRate is < 8000 or > 48000 || format.Channels < 1)
        {
            return new TimedNullStream(format);
        }

        try
        {
            return new MonoGameStream(format);
        }
        catch (Exception)
        {
            return new TimedNullStream(format);
        }
    }

    /// <inheritdoc/>
    public bool PlayWave(byte[] wav, bool loop, bool wait)
    {
        if (!this.available)
        {
            return this.fallback.PlayWave(wav, loop, wait);
        }

        try
        {
            this.StopSound();
            var effect = SoundEffect.FromStream(new MemoryStream(wav));
            this.sound = effect.CreateInstance();
            this.sound.IsLooped = loop;
            this.sound.Play();
            if (wait && !loop)
            {
                Thread.Sleep(effect.Duration);
            }

            return true;
        }
        catch (Exception)
        {
            return this.fallback.PlayWave(wav, loop, wait);
        }
    }

    /// <inheritdoc/>
    public bool PlaySystemSound(string alias, bool wait) => this.fallback.PlaySystemSound(alias, wait);

    /// <inheritdoc/>
    public void StopSound()
    {
        this.sound?.Stop();
        this.sound?.Dispose();
        this.sound = null;
        this.fallback.StopSound();
    }

    /// <summary>Lets MonoGame recycle played buffers when no window runs (console programs with sound).</summary>
    internal static void Dispatch()
    {
        if (GameLoopRunning)
        {
            return;
        }

        lock (DispatchLock)
        {
            try
            {
                FrameworkDispatcher.Update();
            }
            catch (Exception) { }
        }
    }
}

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
}
