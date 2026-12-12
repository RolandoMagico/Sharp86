using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets all listener parameters (DS3DLISTENER). Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "SetAllParameters")]
public static class IDirectSound3DListener_SetAllParameters
{
    public static uint Call(uint self, uint p, uint apply)
    {
        var b = Buffer(self);
        if (b == null || p == 0) return DSERR_INVALIDPARAM;
        float F(uint o) => ReadFloat(p + o);
        b.Position3D = [F(4), F(8), F(12)]; b.Velocity3D = [F(16), F(20), F(24)];
        b.DistanceFactor = F(28); b.RolloffFactor = F(32); b.DopplerFactor = F(36);
        b.Front = [F(40), F(44), F(48)]; b.Top = [F(52), F(56), F(60)];
        return DS_OK;
    }
}
