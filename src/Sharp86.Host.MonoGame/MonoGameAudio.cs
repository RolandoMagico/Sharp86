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
    readonly HeadlessAudio _fallback = new(OperatingSystem.IsMacOS());
    readonly bool _available;
    SoundEffectInstance? _sound;
    static readonly object DispatchLock = new();

    /// <summary>Set while the window runs (its game loop then updates MonoGame's audio buffers).</summary>
    internal static volatile bool GameLoopRunning;

    public MonoGameAudio()
    {
        try
        {
            using var probe = new DynamicSoundEffectInstance(44100, AudioChannels.Stereo);
            this._available = true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"sharp86: no audio output ({ex.GetType().Name}) – sound stays silent.");
        }
    }

    public bool HasOutputDevice => true;

    public IAudioStream? OpenStream(AudioFormat format)
    {
        if (!this._available || format.SampleRate is < 8000 or > 48000 || format.Channels < 1)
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

    public bool PlayWave(byte[] wav, bool loop, bool wait)
    {
        if (!this._available)
        {
            return this._fallback.PlayWave(wav, loop, wait);
        }

        try
        {
            this.StopSound();
            var effect = SoundEffect.FromStream(new MemoryStream(wav));
            this._sound = effect.CreateInstance();
            this._sound.IsLooped = loop;
            this._sound.Play();
            if (wait && !loop)
            {
                Thread.Sleep(effect.Duration);
            }

            return true;
        }
        catch (Exception)
        {
            return this._fallback.PlayWave(wav, loop, wait);
        }
    }

    public bool PlaySystemSound(string alias, bool wait) => this._fallback.PlaySystemSound(alias, wait);

    public void StopSound()
    {
        this._sound?.Stop();
        this._sound?.Dispose();
        this._sound = null;
        this._fallback.StopSound();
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
sealed class MonoGameStream : IAudioStream
{
    readonly TimedNullStream _timing;
    readonly DynamicSoundEffectInstance _instance;
    readonly int _outChannels;
    bool _paused;
    (float Left, float Right) _volume = (1, 1);

    public MonoGameStream(AudioFormat format)
    {
        this.Format = format;
        this._timing = new TimedNullStream(format);
        this._outChannels = format.Channels >= 2 ? 2 : 1;
        this._instance = new DynamicSoundEffectInstance(format.SampleRate, this._outChannels == 2 ? AudioChannels.Stereo : AudioChannels.Mono);
    }

    public AudioFormat Format { get; }
    public long SubmittedBytes => this._timing.SubmittedBytes;

    public long PlayedBytes
    {
        get
        {
            MonoGameAudio.Dispatch();
            return this._timing.PlayedBytes;
        }
    }

    public (float Left, float Right) Volume
    {
        get
        {
            return this._volume;
        }

        set
        {
            this._volume = value;
            float max = Math.Max(value.Left, value.Right);
            this._instance.Volume = Math.Clamp(max, 0f, 1f);
            this._instance.Pan = max <= 0 ? 0 : Math.Clamp((value.Right - value.Left) / max, -1f, 1f);
        }
    }

    public void Submit(ReadOnlySpan<byte> pcm)
    {
        this._timing.Submit(pcm);
        byte[] data = this.Convert(pcm);
        if (data.Length == 0)
        {
            return;
        }

        this._instance.SubmitBuffer(data);
        if (!this._paused && this._instance.State != SoundState.Playing)
        {
            this._instance.Play();
        }
    }

    /// <summary>Converts any PCM format to 16-bit little-endian with one or two channels.</summary>
    byte[] Convert(ReadOnlySpan<byte> pcm)
    {
        var f = this.Format;
        int frames = pcm.Length / f.BlockAlign;
        if (f.BitsPerSample == 16 && !f.IsFloat && f.Channels == this._outChannels)
        {
            return pcm[..(frames * f.BlockAlign)].ToArray();
        }

        var output = new byte[frames * this._outChannels * 2];
        int bytesPerSample = f.BitsPerSample / 8;
        for (int i = 0; i < frames; i++)
        {
            for (int ch = 0; ch < this._outChannels; ch++)
            {
                int o = i * f.BlockAlign + ch * bytesPerSample;
                short s = f.IsFloat && bytesPerSample == 4
                    ? (short)Math.Clamp(BitConverter.ToSingle(pcm.Slice(o, 4)) * 32767f, -32768f, 32767f)
                    : bytesPerSample switch
                    {
                        1 => (short)((pcm[o] - 128) << 8),
                        2 => BitConverter.ToInt16(pcm.Slice(o, 2)),
                        3 => (short)(pcm[o + 1] | pcm[o + 2] << 8),
                        _ => (short)(pcm[o + 2] | pcm[o + 3] << 8),
                    };
                BitConverter.TryWriteBytes(output.AsSpan((i * this._outChannels + ch) * 2), s);
            }
        }

        return output;
    }

    public void Pause()
    {
        this._paused = true;
        this._timing.Pause();
        this._instance.Pause();
    }

    public void Resume()
    {
        this._paused = false;
        this._timing.Resume();
        if (this._instance.PendingBufferCount > 0)
        {
            this._instance.Resume();
        }
    }

    public void Reset()
    {
        this._timing.Reset();
        this._instance.Stop();
    }

    public void Dispose()
    {
        this._instance.Stop();
        this._instance.Dispose();
        this._timing.Dispose();
    }
}
