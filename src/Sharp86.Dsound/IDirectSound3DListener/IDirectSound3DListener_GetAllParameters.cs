using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns all listener parameters (DS3DLISTENER). Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "GetAllParameters")]
public static class IDirectSound3DListener_GetAllParameters
{
    public static uint Call(uint self, uint p)
    {
        var b = Buffer(self);
        if (b == null || p == 0 || M.Read32(p) < 64) return DSERR_INVALIDPARAM;
        WriteVector(p + 4, b.Position3D); WriteVector(p + 16, b.Velocity3D);
        WriteFloat(p + 28, b.DistanceFactor); WriteFloat(p + 32, b.RolloffFactor); WriteFloat(p + 36, b.DopplerFactor);
        WriteVector(p + 40, b.Front); WriteVector(p + 52, b.Top);
        return DS_OK;
    }
}
