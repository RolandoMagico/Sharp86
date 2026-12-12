using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets all 3D parameters (DS3DBUFFER). Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetAllParameters")]
public static class IDirectSound3DBuffer_SetAllParameters
{
    public static uint Call(uint self, uint p, uint apply)
    {
        var b = Buffer(self);
        if (b == null || p == 0) return DSERR_INVALIDPARAM;
        float F(uint o) => ReadFloat(p + o);
        b.Position3D = [F(4), F(8), F(12)]; b.Velocity3D = [F(16), F(20), F(24)];
        b.InsideCone = M.Read32(p + 28); b.OutsideCone = M.Read32(p + 32);
        b.ConeOrientation = [F(36), F(40), F(44)]; b.ConeOutsideVolume = (int)M.Read32(p + 48);
        b.MinDistance = F(52); b.MaxDistance = F(56); b.Mode = M.Read32(p + 60);
        return DS_OK;
    }
}
