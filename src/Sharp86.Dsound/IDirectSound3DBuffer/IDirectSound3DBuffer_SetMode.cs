using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the 3D processing mode. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetMode")]
public static class IDirectSound3DBuffer_SetMode
{
    public static uint Call(uint self, uint mode, uint apply)
    {
        var b = Buffer(self);
        if (b == null || mode > 2) return DSERR_INVALIDPARAM;
        b.Mode = mode;
        return DS_OK;
    }
}
