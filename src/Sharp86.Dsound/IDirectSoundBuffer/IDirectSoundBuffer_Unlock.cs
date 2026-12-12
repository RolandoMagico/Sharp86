using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Ends a Lock. The data was written directly into the buffer, so there is nothing to copy.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Unlock"), ComMethod("IDirectSoundBuffer8", "Unlock")]
public static class IDirectSoundBuffer_Unlock
{
    public static uint Call(uint self, uint ptr1, uint len1, uint ptr2, uint len2) => Buffer(self) == null ? DSERR_INVALIDPARAM : DS_OK;
}
