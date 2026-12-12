using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the device ID of a handle (always 0).</summary>
[Dll("winmm.dll")]
public static class waveOutGetID
{
    public static uint Call(uint h, uint pId)
    {
        if (WaveOut(h) == null) return MMSYSERR_INVALHANDLE;
        if (pId != 0) M.Write32(pId, 0);
        return MMSYSERR_NOERROR;
    }
}
