using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: the IDirectSoundBuffer and IDirectSoundNotify interfaces.</summary>
public static partial class Dsound
{
    /// <summary>Allocates resources for a deferred buffer (always software).</summary>
    [ComMethod("IDirectSoundBuffer8", "AcquireResources")]
    public static uint IDirectSoundBuffer8_AcquireResources(uint self, uint flags, uint count, uint results) => DS_OK;

    /// <summary>Returns an effect object. Not supported (no effects).</summary>
    [ComMethod("IDirectSoundBuffer8", "GetObjectInPath")]
    public static uint IDirectSoundBuffer8_GetObjectInPath(uint self, uint guid, uint index, uint iid, uint ppObject)
    {
        if (ppObject != 0)
        {
            M.Write32(ppObject, 0);
        }

        return DSERR_UNSUPPORTED;
    }

    /// <summary>Sets DMO effects (echo, reverb …). Not supported.</summary>
    [ComMethod("IDirectSoundBuffer8", "SetFX")]
    public static uint IDirectSoundBuffer8_SetFX(uint self, uint count, uint descs, uint results) => count == 0 ? DS_OK : DSERR_UNSUPPORTED;

    /// <summary>Returns the buffer flags and size.</summary>
    [ComMethod("IDirectSoundBuffer", "GetCaps")]
    [ComMethod("IDirectSoundBuffer8", "GetCaps")]
    public static uint IDirectSoundBuffer_GetCaps(uint self, uint caps)
    {
        var b = Buffer(self);
        if (b == null || caps == 0 || M.Read32(caps) < 20)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(caps + 4, b.Flags);
        M.Write32(caps + 8, b.Size);
        M.Write32(caps + 12, 0);
        M.Write32(caps + 16, 0);
        return DS_OK;
    }

    /// <summary>Returns the play cursor (audible position) and write cursor (data already consumed by the mixer).</summary>
    [ComMethod("IDirectSoundBuffer", "GetCurrentPosition")]
    [ComMethod("IDirectSoundBuffer8", "GetCurrentPosition")]
    public static uint IDirectSoundBuffer_GetCurrentPosition(uint self, uint pPlay, uint pWrite)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        if (pPlay != 0)
        {
            M.Write32(pPlay, b.PlayCursor);
        }

        if (pWrite != 0)
        {
            M.Write32(pWrite, b.WriteCursor);
        }

        return DS_OK;
    }

    /// <summary>Returns the WAVEFORMATEX of the buffer.</summary>
    [ComMethod("IDirectSoundBuffer", "GetFormat")]
    [ComMethod("IDirectSoundBuffer8", "GetFormat")]
    public static uint IDirectSoundBuffer_GetFormat(uint self, uint pwfx, uint size, uint pWritten)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        if (pwfx == 0)
        {
            if (pWritten == 0)
            {
                return DSERR_INVALIDPARAM;
            }

            M.Write32(pWritten, 18);
            return DS_OK;
        }

        if (size < 16)
        {
            return DSERR_INVALIDPARAM;
        }

        WriteFormat(pwfx, b.Format);
        if (pWritten != 0)
        {
            M.Write32(pWritten, Math.Min(size, 18u));
        }

        return DS_OK;
    }

    /// <summary>Returns the playback sample rate.</summary>
    [ComMethod("IDirectSoundBuffer", "GetFrequency")]
    [ComMethod("IDirectSoundBuffer8", "GetFrequency")]
    public static uint IDirectSoundBuffer_GetFrequency(uint self, uint pFrequency)
    {
        var b = Buffer(self);
        if (b == null || pFrequency == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((b.Flags & DSBCAPS_CTRLFREQUENCY) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        M.Write32(pFrequency, b.Frequency);
        return DS_OK;
    }

    /// <summary>Returns the stereo pan (-10000 left … 10000 right).</summary>
    [ComMethod("IDirectSoundBuffer", "GetPan")]
    [ComMethod("IDirectSoundBuffer8", "GetPan")]
    public static uint IDirectSoundBuffer_GetPan(uint self, uint pPan)
    {
        var b = Buffer(self);
        if (b == null || pPan == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((b.Flags & DSBCAPS_CTRLPAN) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        M.Write32(pPan, (uint)(b.IsPrimary ? Mixer.Instance.MasterPan : b.Pan));
        return DS_OK;
    }

    /// <summary>Returns whether the buffer is playing and looping.</summary>
    [ComMethod("IDirectSoundBuffer", "GetStatus")]
    [ComMethod("IDirectSoundBuffer8", "GetStatus")]
    public static uint IDirectSoundBuffer_GetStatus(uint self, uint pStatus)
    {
        var b = Buffer(self);
        if (b == null || pStatus == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        uint status = DSBSTATUS_LOCSOFTWARE;
        if (b.Playing)
        {
            status |= DSBSTATUS_PLAYING | (b.Looping ? DSBSTATUS_LOOPING : 0);
        }

        M.Write32(pStatus, status);
        return DS_OK;
    }

    /// <summary>Returns the volume in hundredths of a decibel (0 = full).</summary>
    [ComMethod("IDirectSoundBuffer", "GetVolume")]
    [ComMethod("IDirectSoundBuffer8", "GetVolume")]
    public static uint IDirectSoundBuffer_GetVolume(uint self, uint pVolume)
    {
        var b = Buffer(self);
        if (b == null || pVolume == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((b.Flags & DSBCAPS_CTRLVOLUME) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        M.Write32(pVolume, (uint)(b.IsPrimary ? Mixer.Instance.MasterVolume : b.Volume));
        return DS_OK;
    }

    /// <summary>Buffers from CreateSoundBuffer are already initialized.</summary>
    [ComMethod("IDirectSoundBuffer", "Initialize")]
    [ComMethod("IDirectSoundBuffer8", "Initialize")]
    public static uint IDirectSoundBuffer_Initialize(uint self, uint ds, uint desc) => DSERR_ALREADYINITIALIZED;

    /// <summary>Returns pointers into the buffer memory for writing (two parts when the range wraps around).</summary>
    [ComMethod("IDirectSoundBuffer", "Lock")]
    [ComMethod("IDirectSoundBuffer8", "Lock")]
    public static uint IDirectSoundBuffer_Lock(uint self, uint offset, uint bytes, uint ppPtr1, uint pLen1, uint ppPtr2, uint pLen2, uint flags)
    {
        var b = Buffer(self);
        if (b == null || ppPtr1 == 0 || pLen1 == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((flags & DSBLOCK_FROMWRITECURSOR) != 0)
        {
            offset = b.WriteCursor;
        }

        if ((flags & DSBLOCK_ENTIREBUFFER) != 0)
        {
            offset = 0;
            bytes = b.Size;
        }

        if (offset >= b.Size || bytes == 0 || bytes > b.Size)
        {
            return DSERR_INVALIDPARAM;
        }

        // The data lives in guest memory, so the program gets pointers straight into the buffer (wrapping at the end)
        uint len1 = Math.Min(bytes, b.Size - offset);
        M.Write32(ppPtr1, b.Memory + offset);
        M.Write32(pLen1, len1);
        if (ppPtr2 != 0)
        {
            M.Write32(ppPtr2, len1 < bytes ? b.Memory : 0);
        }

        if (pLen2 != 0)
        {
            M.Write32(pLen2, bytes - len1);
        }

        return DS_OK;
    }

    /// <summary>Starts playback (once or looping); the mixer picks the buffer up immediately.</summary>
    [ComMethod("IDirectSoundBuffer", "Play")]
    [ComMethod("IDirectSoundBuffer8", "Play")]
    public static uint IDirectSoundBuffer_Play(uint self, uint reserved, uint priority, uint flags)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        if (b.IsPrimary)
        {
            if ((flags & DSBPLAY_LOOPING) == 0)
            {
                return DSERR_INVALIDPARAM;
            }

            b.Playing = true;
            return DS_OK;
        }

        // A new run: events still scheduled for an earlier run must not affect it
        if (!b.Playing || b.Draining)
        {
            b.Generation++;
        }

        b.Draining = false;
        b.Looping = (flags & DSBPLAY_LOOPING) != 0;
        b.Playing = true;
        Mixer.Instance.Add(b);
        return DS_OK;
    }

    /// <summary>Restores a lost buffer. Buffers are never lost in the emulator.</summary>
    [ComMethod("IDirectSoundBuffer", "Restore")]
    [ComMethod("IDirectSoundBuffer8", "Restore")]
    public static uint IDirectSoundBuffer_Restore(uint self) => Buffer(self) == null ? DSERR_INVALIDPARAM : DS_OK;

    /// <summary>Moves the play position (in bytes).</summary>
    [ComMethod("IDirectSoundBuffer", "SetCurrentPosition")]
    [ComMethod("IDirectSoundBuffer8", "SetCurrentPosition")]
    public static uint IDirectSoundBuffer_SetCurrentPosition(uint self, uint position)
    {
        var b = Buffer(self);
        if (b == null || b.IsPrimary)
        {
            return DSERR_INVALIDCALL;
        }

        if (position >= b.Size)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Position = position / (uint)b.Format.BlockAlign;
        return DS_OK;
    }

    /// <summary>Sets the format of the primary buffer (stored; mixing always runs at 44.1 kHz stereo).</summary>
    [ComMethod("IDirectSoundBuffer", "SetFormat")]
    [ComMethod("IDirectSoundBuffer8", "SetFormat")]
    public static uint IDirectSoundBuffer_SetFormat(uint self, uint pwfx)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        if (!b.IsPrimary)
        {
            return DSERR_INVALIDCALL;
        }

        var f = ReadFormat(pwfx);
        if (f == null)
        {
            return DSERR_BADFORMAT;
        }

        // The mixer always produces 44.1 kHz stereo; the primary format is only stored and reported
        b.Format = f.Value;
        b.Frequency = (uint)f.Value.SampleRate;
        Trace($"primary format set to {f.Value}");
        return DS_OK;
    }

    /// <summary>Changes the playback sample rate (pitch); 0 restores the original rate.</summary>
    [ComMethod("IDirectSoundBuffer", "SetFrequency")]
    [ComMethod("IDirectSoundBuffer8", "SetFrequency")]
    public static uint IDirectSoundBuffer_SetFrequency(uint self, uint frequency)
    {
        var b = Buffer(self);
        if (b == null || b.IsPrimary)
        {
            return DSERR_INVALIDCALL;
        }

        if ((b.Flags & DSBCAPS_CTRLFREQUENCY) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        if (frequency == 0)
        {
            frequency = (uint)b.Format.SampleRate;   // DSBFREQUENCY_ORIGINAL
        }

        if (frequency < DSBFREQUENCY_MIN || frequency > DSBFREQUENCY_MAX)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Frequency = frequency;
        return DS_OK;
    }

    /// <summary>Sets the stereo pan (-10000 left … 10000 right).</summary>
    [ComMethod("IDirectSoundBuffer", "SetPan")]
    [ComMethod("IDirectSoundBuffer8", "SetPan")]
    public static uint IDirectSoundBuffer_SetPan(uint self, int pan)
    {
        var b = Buffer(self);
        if (b == null || pan < DSBPAN_LEFT || pan > DSBPAN_RIGHT)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((b.Flags & DSBCAPS_CTRLPAN) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        if (b.IsPrimary)
        {
            Mixer.Instance.MasterPan = pan;
        }
        else
        {
            b.Pan = pan;
        }

        return DS_OK;
    }

    /// <summary>Sets the volume (-10000 … 0 hundredths of a decibel); on the primary buffer it is the master volume.</summary>
    [ComMethod("IDirectSoundBuffer", "SetVolume")]
    [ComMethod("IDirectSoundBuffer8", "SetVolume")]
    public static uint IDirectSoundBuffer_SetVolume(uint self, int volume)
    {
        var b = Buffer(self);
        if (b == null || volume < DSBVOLUME_MIN || volume > DSBVOLUME_MAX)
        {
            return DSERR_INVALIDPARAM;
        }

        if ((b.Flags & DSBCAPS_CTRLVOLUME) == 0)
        {
            return DSERR_CONTROLUNAVAIL;
        }

        if (b.IsPrimary)
        {
            Mixer.Instance.MasterVolume = volume;
        }
        else
        {
            b.Volume = volume;
        }

        return DS_OK;
    }

    /// <summary>Stops playback; the position is kept.</summary>
    [ComMethod("IDirectSoundBuffer", "Stop")]
    [ComMethod("IDirectSoundBuffer8", "Stop")]
    public static uint IDirectSoundBuffer_Stop(uint self)
    {
        var b = Buffer(self);
        if (b == null)
        {
            return DSERR_INVALIDPARAM;
        }

        b.Stop();
        return DS_OK;
    }

    /// <summary>Ends a Lock. The data was written directly into the buffer, so there is nothing to copy.</summary>
    [ComMethod("IDirectSoundBuffer", "Unlock")]
    [ComMethod("IDirectSoundBuffer8", "Unlock")]
    public static uint IDirectSoundBuffer_Unlock(uint self, uint ptr1, uint len1, uint ptr2, uint len2) => Buffer(self) == null ? DSERR_INVALIDPARAM : DS_OK;

    /// <summary>Sets events that are signaled when playback passes given offsets (or stops).</summary>
    [ComMethod("IDirectSoundNotify", "SetNotificationPositions")]
    public static uint IDirectSoundNotify_SetNotificationPositions(uint self, uint count, uint positions)
    {
        var b = Buffer(self);
        if (b == null || (count > 0 && positions == 0))
        {
            return DSERR_INVALIDPARAM;
        }

        if (b.Playing)
        {
            return DSERR_INVALIDCALL;
        }

        var list = new List<(uint, uint)>();
        for (uint i = 0; i < count; i++)
        {
            uint offset = M.Read32(positions + (i * 8)), ev = M.Read32(positions + (i * 8) + 4);
            if (offset != DSBPN_OFFSETSTOP && offset >= b.Size)
            {
                return DSERR_INVALIDPARAM;
            }

            list.Add((offset, ev));
        }

        b.Notifications = list;
        return DS_OK;
    }
}
