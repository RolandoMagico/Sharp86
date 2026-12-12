using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the listener orientation. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "GetOrientation")]
public static class IDirectSound3DListener_GetOrientation
{
    public static uint Call(uint self, uint pFront, uint pTop)
    {
        var b = Buffer(self);
        if (b == null || pFront == 0 || pTop == 0) return DSERR_INVALIDPARAM;
        WriteVector(pFront, b.Front);
        WriteVector(pTop, b.Top);
        return DS_OK;
    }
}
