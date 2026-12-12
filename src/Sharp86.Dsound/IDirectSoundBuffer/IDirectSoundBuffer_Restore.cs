using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Restores a lost buffer. Buffers are never lost in the emulator.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Restore"), ComMethod("IDirectSoundBuffer8", "Restore")]
public static class IDirectSoundBuffer_Restore
{
    public static uint Call(uint self) => Buffer(self) == null ? DSERR_INVALIDPARAM : DS_OK;
}
