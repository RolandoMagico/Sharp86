using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns all 3D parameters (DS3DBUFFER). Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetAllParameters")]
public static class IDirectSound3DBuffer_GetAllParameters
{
    public static uint Call(uint self, uint p)
    {
        var b = Buffer(self);
        if (b == null || p == 0 || M.Read32(p) < 64) return DSERR_INVALIDPARAM;
        WriteVector(p + 4, b.Position3D); WriteVector(p + 16, b.Velocity3D);
        M.Write32(p + 28, b.InsideCone); M.Write32(p + 32, b.OutsideCone);
        WriteVector(p + 36, b.ConeOrientation); M.Write32(p + 48, (uint)b.ConeOutsideVolume);
        WriteFloat(p + 52, b.MinDistance); WriteFloat(p + 56, b.MaxDistance); M.Write32(p + 60, b.Mode);
        return DS_OK;
    }
}
