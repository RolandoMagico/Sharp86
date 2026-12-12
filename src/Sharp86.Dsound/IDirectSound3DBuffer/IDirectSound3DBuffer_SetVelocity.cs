using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the sound source velocity. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetVelocity")]
public static class IDirectSound3DBuffer_SetVelocity
{
    public static uint Call(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.Velocity3D = [x, y, z];
        return DS_OK;
    }
}
