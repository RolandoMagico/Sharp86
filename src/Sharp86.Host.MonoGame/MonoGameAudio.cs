using Microsoft.Xna.Framework.Audio;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Sound output: PlaySound uses MonoGame, streams go directly to OpenAL as 16-bit PCM; their progress
/// (PlayedBytes, which drives WOM_DONE and DirectSound's play cursor) is measured in real time like the silent
/// stream, so timing stays stable. Without an audio device everything stays silent but keeps its timing.
/// </summary>
public sealed class MonoGameAudio : IHostAudio
{
    private readonly HeadlessAudio fallback = new(OperatingSystem.IsMacOS());
    private readonly bool available;
    private SoundEffectInstance? sound;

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
        if (!this.available || !OpenAl.Initialize() || format.SampleRate is < 8000 or > 48000 || format.Channels < 1)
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
        if (this.sound is { IsDisposed: false })
        {
            // MonoGame disposes it when the window closes
            this.sound.Dispose();
        }

        this.sound = null;
        this.fallback.StopSound();
    }
}
