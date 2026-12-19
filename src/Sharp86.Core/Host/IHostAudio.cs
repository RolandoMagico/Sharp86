namespace Sharp86.Host;

/// <summary>Sound output of the host.</summary>
public interface IHostAudio
{
    /// <summary>Gets a value indicating whether the backend offers a wave output device.</summary>
    bool HasOutputDevice { get; }

    /// <summary>Opens a streaming output (used by waveOut*, later DirectSound).</summary>
    /// <param name="format">PCM format of the data.</param>
    /// <returns>The stream, or null if the format is not supported.</returns>
    IAudioStream? OpenStream(AudioFormat format);

    /// <summary>Plays a complete RIFF/WAVE image (PlaySound).</summary>
    /// <param name="wav">Content of the WAV file.</param>
    /// <param name="loop">Repeat the sound until it is stopped.</param>
    /// <param name="wait">Return only after the sound has ended (ignored for a repeated sound).</param>
    /// <returns>False if the sound cannot be played.</returns>
    bool PlayWave(byte[] wav, bool loop, bool wait);

    /// <summary>Plays a Windows system sound alias such as "SystemAsterisk" (PlaySound with SND_ALIAS).</summary>
    /// <param name="alias">Name of the system sound.</param>
    /// <param name="wait">Return only after the sound has ended.</param>
    /// <returns>False if the sound is unknown or cannot be played.</returns>
    bool PlaySystemSound(string alias, bool wait);

    /// <summary>Stops the sound started with PlayWave/PlaySystemSound.</summary>
    void StopSound();
}
