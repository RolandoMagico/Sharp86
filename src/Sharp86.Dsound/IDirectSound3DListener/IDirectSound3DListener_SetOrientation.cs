using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the listener orientation. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "SetOrientation")]
public static class IDirectSound3DListener_SetOrientation
{
    public static uint Call(uint self, float xf, float yf, float zf, float xt, float yt, float zt, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.Front = [xf, yf, zf];
        b.Top = [xt, yt, zt];
        return DS_OK;
    }
}
