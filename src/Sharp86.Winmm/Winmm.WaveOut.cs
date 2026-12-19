using System.Text;
using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>winmm.dll: wave output.</content>
public static partial class Winmm
{
    public static (float, float) MasterVolume = (1, 1);

    public static WaveOutDevice? WaveOut(uint h) => E.Handles.Get<WaveOutDevice>(h);

    public static uint EncodeVolume((float l, float r) v) => (uint)(v.l * 0xFFFF) | ((uint)(v.r * 0xFFFF) << 16);

    public static (float Left, float Right) DecodeVolume(uint v) => ((v & 0xFFFF) / 65535f, (v >> 16) / 65535f);

    /// <summary>Writes an MMTIME structure for a byte position.</summary>
    public static void WriteTime(uint pmmt, long bytes, AudioFormat fmt)
    {
        uint type = M.Read32(pmmt);
        switch (type)
        {
            case TIME_MS: M.Write32(pmmt + 4, (uint)(bytes * 1000 / Math.Max(fmt.BytesPerSecond, 1))); break;
            case TIME_SAMPLES: M.Write32(pmmt + 4, (uint)(bytes / Math.Max(fmt.BlockAlign, 1))); break;
            default: M.Write32(pmmt, TIME_BYTES); M.Write32(pmmt + 4, (uint)bytes); break;
        }
    }

    // ------------------------------------------------------------------ device capabilities

    /// <summary>Writes WAVEOUTCAPS (A: 52 bytes, W: 84 bytes), cut to the size given by the program.</summary>
    public static void WriteWaveOutCaps(uint p, uint size, bool wide)
    {
        int nameBytes = wide ? 64 : 32;
        var buf = new byte[8 + nameBytes + 12];
        BitConverter.GetBytes((ushort)1).CopyTo(buf, 0);       // wMid: MM_MICROSOFT
        BitConverter.GetBytes((ushort)2).CopyTo(buf, 2);       // wPid: MM_WAVE_MAPPER
        BitConverter.GetBytes(0x0100u).CopyTo(buf, 4);         // vDriverVersion
        var name = wide ? Encoding.Unicode.GetBytes("Sharp86 Audio Output") : Encoding.ASCII.GetBytes("Sharp86 Audio Output");
        name.CopyTo(buf, 8);
        BitConverter.GetBytes(0x000FFFFFu).CopyTo(buf, 8 + nameBytes);     // dwFormats: all WAVE_FORMAT_* flags
        BitConverter.GetBytes((ushort)2).CopyTo(buf, 8 + nameBytes + 4);   // wChannels
        BitConverter.GetBytes(0x0Cu).CopyTo(buf, 8 + nameBytes + 8);       // dwSupport: VOLUME | LRVOLUME
        M.Write(p, buf.AsSpan(0, (int)Math.Min(size, (uint)buf.Length)));
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Breaks a playback loop (loops are expanded when written, so nothing to do).</summary>
    [Export]
    public static uint waveOutBreakLoop(uint h) => WaveOut(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;

    /// <summary>Closes the wave output device (fails while buffers are still queued).</summary>
    [Export]
    public static uint waveOutClose(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (dev.Pending.Count > 0)
        {
            return WAVERR_STILLPLAYING;
        }

        E.Async.Unregister(dev);
        dev.Stream.Dispose();
        Notify(dev.Flags, dev.Callback, h, WOM_CLOSE, dev.Instance, 0, 0);
        E.Handles.Close(h);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the capabilities of the wave output device.</summary>
    [Export]
    public static uint waveOutGetDevCapsA(uint id, uint caps, uint size)
    {
        if (id != 0 && id != WAVE_MAPPER && WaveOut(id) == null)
        {
            return MMSYSERR_BADDEVICEID;
        }

        WriteWaveOutCaps(caps, size, false);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the capabilities of the wave output device.</summary>
    [Export]
    public static uint waveOutGetDevCapsW(uint id, uint caps, uint size)
    {
        if (id != 0 && id != WAVE_MAPPER && WaveOut(id) == null)
        {
            return MMSYSERR_BADDEVICEID;
        }

        WriteWaveOutCaps(caps, size, true);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the description of a waveOut error code.</summary>
    [Export]
    public static uint waveOutGetErrorTextA(uint error, uint text, uint size) => ErrorTextOut(error, text, size, false);

    /// <summary>Returns the description of a waveOut error code.</summary>
    [Export]
    public static uint waveOutGetErrorTextW(uint error, uint text, uint size) => ErrorTextOut(error, text, size, true);

    /// <summary>Returns the device ID of a handle (always 0).</summary>
    [Export]
    public static uint waveOutGetID(uint h, uint pId)
    {
        if (WaveOut(h) == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (pId != 0)
        {
            M.Write32(pId, 0);
        }

        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the number of wave output devices (1 if the host offers audio output).</summary>
    [Export]
    public static uint waveOutGetNumDevs() => Audio.HasOutputDevice ? 1u : 0u;

    /// <summary>Not supported by the emulated device (as on most real devices).</summary>
    [Export]
    public static uint waveOutGetPitch(uint h, uint p) => MMSYSERR_NOTSUPPORTED;

    /// <summary>Not supported by the emulated device (as on most real devices).</summary>
    [Export]
    public static uint waveOutGetPlaybackRate(uint h, uint p) => MMSYSERR_NOTSUPPORTED;

    /// <summary>Returns the playback position.</summary>
    [Export]
    public static uint waveOutGetPosition(uint h, uint pmmt, uint size)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (pmmt == 0 || size < 8)
        {
            return MMSYSERR_INVALPARAM;
        }

        WriteTime(pmmt, dev.Stream.PlayedBytes, dev.Stream.Format);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the volume (low word left, high word right).</summary>
    [Export]
    public static uint waveOutGetVolume(uint h, uint pVolume)
    {
        if (pVolume == 0)
        {
            return MMSYSERR_INVALPARAM;
        }

        var dev = WaveOut(h);
        M.Write32(pVolume, EncodeVolume(dev?.Stream.Volume ?? MasterVolume));
        return MMSYSERR_NOERROR;
    }

    /// <summary>Sends a driver message. Not supported.</summary>
    [Export]
    public static uint waveOutMessage(uint h, uint msg, uint p1, uint p2) => MMSYSERR_NOTSUPPORTED;

    /// <summary>Opens the wave output device for a PCM or float format; the data goes to a host audio stream.</summary>
    [Export]
    public static uint waveOutOpen(uint phwo, uint id, uint pwfx, uint callback, uint instance, uint flags)
    {
        if (!Audio.HasOutputDevice || (id != 0 && id != WAVE_MAPPER))
        {
            return MMSYSERR_BADDEVICEID;
        }

        var format = ReadFormat(pwfx);
        if (format == null)
        {
            return WAVERR_BADFORMAT;
        }

        if ((flags & WAVE_FORMAT_QUERY) != 0)
        {
            return MMSYSERR_NOERROR;
        }

        var stream = Audio.OpenStream(format.Value);
        if (stream == null)
        {
            return WAVERR_BADFORMAT;
        }

        stream.Volume = MasterVolume;
        var dev = new WaveOutDevice(stream, flags, callback, instance);
        dev.Handle = E.Handles.Add(dev);
        if (phwo != 0)
        {
            M.Write32(phwo, dev.Handle);
        }

        E.Async.Register(dev);
        Trace($"waveOutOpen: {format.Value} -> handle 0x{dev.Handle:X} ({E.Host.Name})");
        Notify(flags, callback, dev.Handle, WOM_OPEN, instance, 0, 0);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Pauses playback.</summary>
    [Export]
    public static uint waveOutPause(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        dev.Stream.Pause();
        return MMSYSERR_NOERROR;
    }

    /// <summary>Prepares a WAVEHDR for playback.</summary>
    [Export]
    public static uint waveOutPrepareHeader(uint h, uint hdr, uint size)
    {
        if (WaveOut(h) == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (hdr == 0 || size < 32)
        {
            return MMSYSERR_INVALPARAM;
        }

        M.Write32(hdr + 16, (M.Read32(hdr + 16) & ~WHDR_DONE) | WHDR_PREPARED);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Stops playback and returns all queued buffers (marked done).</summary>
    [Export]
    public static uint waveOutReset(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        dev.Stream.Reset();
        while (dev.Pending.Count > 0)
        {
            dev.Complete(dev.Pending.Dequeue().header);
        }

        return MMSYSERR_NOERROR;
    }

    /// <summary>Resumes paused playback.</summary>
    [Export]
    public static uint waveOutRestart(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        dev.Stream.Resume();
        return MMSYSERR_NOERROR;
    }

    /// <summary>Not supported by the emulated device (as on most real devices).</summary>
    [Export]
    public static uint waveOutSetPitch(uint h, uint value) => MMSYSERR_NOTSUPPORTED;

    /// <summary>Not supported by the emulated device (as on most real devices).</summary>
    [Export]
    public static uint waveOutSetPlaybackRate(uint h, uint value) => MMSYSERR_NOTSUPPORTED;

    /// <summary>Sets the volume of a device handle, or the master volume for device ID 0.</summary>
    [Export]
    public static uint waveOutSetVolume(uint h, uint volume)
    {
        var v = DecodeVolume(volume);
        var dev = WaveOut(h);
        if (dev != null)
        {
            dev.Stream.Volume = v;
        }
        else
        {
            MasterVolume = v;
        }

        return MMSYSERR_NOERROR;
    }

    /// <summary>Releases a prepared WAVEHDR.</summary>
    [Export]
    public static uint waveOutUnprepareHeader(uint h, uint hdr, uint size)
    {
        if (WaveOut(h) == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        uint flags = M.Read32(hdr + 16);
        if ((flags & WHDR_INQUEUE) != 0)
        {
            return WAVERR_STILLPLAYING;
        }

        M.Write32(hdr + 16, flags & ~WHDR_PREPARED);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Queues a block of audio data; WOM_DONE is sent once the host has played it.</summary>
    [Export]
    public static uint waveOutWrite(uint h, uint hdr, uint size)
    {
        var dev = WaveOut(h);
        if (dev == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        uint flags = M.Read32(hdr + 16);
        if ((flags & WHDR_PREPARED) == 0)
        {
            return WAVERR_UNPREPARED;
        }

        if ((flags & WHDR_INQUEUE) != 0)
        {
            return WAVERR_STILLPLAYING;
        }

        var data = M.ReadBytes(M.Read32(hdr), (int)M.Read32(hdr + 4));

        // A single block with BEGINLOOP|ENDLOOP is repeated dwLoops times
        uint loops = (flags & (WHDR_BEGINLOOP | WHDR_ENDLOOP)) == (WHDR_BEGINLOOP | WHDR_ENDLOOP) ? Math.Clamp(M.Read32(hdr + 20), 1u, 1000u) : 1u;
        for (uint i = 0; i < loops; i++)
        {
            dev.Stream.Submit(data);
        }

        M.Write32(hdr + 16, (flags & ~WHDR_DONE) | WHDR_INQUEUE);
        dev.Pending.Enqueue((hdr, dev.Stream.SubmittedBytes));
        return MMSYSERR_NOERROR;
    }

    /// <summary>An open waveOut device: forwards PCM blocks to a host stream and reports finished blocks.</summary>
    public sealed class WaveOutDevice(IAudioStream stream, uint flags, uint callback, uint instance) : IAsyncSource
    {
        public uint Handle;

        public readonly Queue<(uint header, long end)> Pending = new();

        public IAudioStream Stream { get; } = stream;

        public uint Flags { get; } = flags;

        public uint Callback { get; } = callback;

        public uint Instance { get; } = instance;

        public bool HasDueWork => this.Pending.Count > 0 && this.Pending.Peek().end <= this.Stream.PlayedBytes;

        public void Poll()
        {
            long played = this.Stream.PlayedBytes;
            while (this.Pending.Count > 0 && this.Pending.Peek().end <= played)
            {
                this.Complete(this.Pending.Dequeue().header);
            }
        }

        /// <summary>Marks a header as done and sends WOM_DONE.</summary>
        public void Complete(uint header)
        {
            M.Write32(header + 16, (M.Read32(header + 16) & ~WHDR_INQUEUE) | WHDR_DONE);
            Notify(this.Flags, this.Callback, this.Handle, WOM_DONE, this.Instance, header, 0);
        }
    }
}
