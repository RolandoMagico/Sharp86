using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns an effect object. Not supported (no effects).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer8", "GetObjectInPath")]
public static class IDirectSoundBuffer8_GetObjectInPath
{
    public static uint Call(uint self, uint guid, uint index, uint iid, uint ppObject)
    {
        if (ppObject != 0) M.Write32(ppObject, 0);
        return DSERR_UNSUPPORTED;
    }
}
