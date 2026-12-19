using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: the IDirectSound interfaces.</summary>
public static partial class Dsound
{
    // ------------------------------------------------------------------ device object (IDirectSound / IDirectSound8)

    public sealed class SoundDevice : ComObject
    {
        public bool Is8;
        public uint CooperativeLevel;
        public uint SpeakerConfig = 0x00000004; // DSSPEAKER_STEREO
        public SoundBuffer? Primary;

        public override string? InterfaceFor(Guid iid) =>
            iid == IDirectSound.Iid ? "IDirectSound" : iid == IDirectSound8.Iid ? "IDirectSound8" : null;

        public override void OnFinalRelease()
        {
            Trace("device released");
            Mixer.Instance.StopAll();
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Reports whether the driver is certified (it is not).</summary>
    [ComMethod("IDirectSound8", "VerifyCertification")]
    public static uint IDirectSound8_VerifyCertification(uint self, uint pCertified)
    {
        if (pCertified == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(pCertified, 1); // DS_UNCERTIFIED
        return DS_OK;
    }

    /// <summary>Moves hardware memory together (nothing to do with software mixing).</summary>
    [ComMethod("IDirectSound", "Compact")]
    [ComMethod("IDirectSound8", "Compact")]
    public static uint IDirectSound_Compact(uint self) => Device(self) == null ? DSERR_INVALIDPARAM : DS_OK;

    /// <summary>Creates the primary buffer or a secondary sound buffer.</summary>
    [ComMethod("IDirectSound", "CreateSoundBuffer")]
    [ComMethod("IDirectSound8", "CreateSoundBuffer")]
    public static uint IDirectSound_CreateSoundBuffer(uint self, uint desc, uint ppBuffer, uint outer)
    {
        var dev = Device(self);
        if (dev == null || desc == 0 || ppBuffer == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if (outer != 0)
        {
            return DSERR_NOAGGREGATION;
        }

        M.Write32(ppBuffer, 0);
        return CreateBuffer(dev, desc, ppBuffer);
    }

    /// <summary>Creates a second buffer that shares the audio data of the original (independent position and state).</summary>
    [ComMethod("IDirectSound", "DuplicateSoundBuffer")]
    [ComMethod("IDirectSound8", "DuplicateSoundBuffer")]
    public static uint IDirectSound_DuplicateSoundBuffer(uint self, uint original, uint ppDuplicate)
    {
        var dev = Device(self);
        var src = Buffer(original);
        if (dev == null || src == null || ppDuplicate == 0 || src.IsPrimary)
        {
            return DSERR_INVALIDPARAM;
        }

        var copy = new SoundBuffer
        {
            Device = dev,
            Flags = src.Flags,
            Memory = src.Memory,
            Size = src.Size,
            Format = src.Format,
            Frequency = src.Frequency,
            Volume = src.Volume,
            Pan = src.Pan,
            SharedMemory = true,
        };
        M.Write32(ppDuplicate, Sharp86.Api.W.E.Com.Expose(copy, "IDirectSoundBuffer"));
        return DS_OK;
    }

    /// <summary>Returns the device capabilities (software mixing only).</summary>
    [ComMethod("IDirectSound", "GetCaps")]
    [ComMethod("IDirectSound8", "GetCaps")]
    public static uint IDirectSound_GetCaps(uint self, uint caps)
    {
        if (Device(self) == null || caps == 0 || M.Read32(caps) < 96)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Fill(caps + 4, 0, 92);
        M.Write32(caps + 4, 0xF1F);         // PRIMARY mono/stereo/8/16 bit, CONTINUOUSRATE, SECONDARY mono/stereo/8/16 bit
        M.Write32(caps + 8, DSBFREQUENCY_MIN);
        M.Write32(caps + 12, DSBFREQUENCY_MAX);
        M.Write32(caps + 16, 1);            // dwPrimaryBuffers
        return DS_OK;
    }

    /// <summary>Returns the speaker configuration (stereo).</summary>
    [ComMethod("IDirectSound", "GetSpeakerConfig")]
    [ComMethod("IDirectSound8", "GetSpeakerConfig")]
    public static uint IDirectSound_GetSpeakerConfig(uint self, uint pConfig)
    {
        var dev = Device(self);
        if (dev == null || pConfig == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(pConfig, dev.SpeakerConfig);
        return DS_OK;
    }

    /// <summary>Objects from DirectSoundCreate are already initialized.</summary>
    [ComMethod("IDirectSound", "Initialize")]
    [ComMethod("IDirectSound8", "Initialize")]
    public static uint IDirectSound_Initialize(uint self, uint guid) => DSERR_ALREADYINITIALIZED;

    /// <summary>Sets the cooperative level (normal, priority, exclusive, write-primary).</summary>
    [ComMethod("IDirectSound", "SetCooperativeLevel")]
    [ComMethod("IDirectSound8", "SetCooperativeLevel")]
    public static uint IDirectSound_SetCooperativeLevel(uint self, uint hwnd, uint level)
    {
        var dev = Device(self);
        if (dev == null || level is < 1 or > 4)
        {
            return DSERR_INVALIDPARAM;
        }

        dev.CooperativeLevel = level;
        return DS_OK;
    }

    /// <summary>Stores the speaker configuration (mixing stays stereo).</summary>
    [ComMethod("IDirectSound", "SetSpeakerConfig")]
    [ComMethod("IDirectSound8", "SetSpeakerConfig")]
    public static uint IDirectSound_SetSpeakerConfig(uint self, uint config)
    {
        var dev = Device(self);
        if (dev == null)
        {
            return DSERR_INVALIDPARAM;
        }

        dev.SpeakerConfig = config;
        return DS_OK;
    }
}
