using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the sound source position. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetPosition")]
public static class IDirectSound3DBuffer_SetPosition
{
    public static uint Call(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.Position3D = [x, y, z];
        return DS_OK;
    }
}
