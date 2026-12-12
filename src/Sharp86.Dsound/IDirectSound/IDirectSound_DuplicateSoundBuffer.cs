using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates a second buffer that shares the audio data of the original (independent position and state).</summary>
[Dll(Dll), ComMethod("IDirectSound", "DuplicateSoundBuffer"), ComMethod("IDirectSound8", "DuplicateSoundBuffer")]
public static class IDirectSound_DuplicateSoundBuffer
{
    public static uint Call(uint self, uint original, uint ppDuplicate)
    {
        var dev = Device(self);
        var src = Buffer(original);
        if (dev == null || src == null || ppDuplicate == 0 || src.IsPrimary) return DSERR_INVALIDPARAM;
        var copy = new SoundBuffer
        {
            Device = dev, Flags = src.Flags, Memory = src.Memory, Size = src.Size, Format = src.Format,
            Frequency = src.Frequency, Volume = src.Volume, Pan = src.Pan, SharedMemory = true,
        };
        M.Write32(ppDuplicate, Sharp86.Api.W.E.Com.Expose(copy, "IDirectSoundBuffer"));
        return DS_OK;
    }
}
