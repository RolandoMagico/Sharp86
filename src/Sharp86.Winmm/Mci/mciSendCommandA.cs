using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Sends an MCI command message. Stub: MCI_CLOSE/STOP/PAUSE succeed, everything else reports that no device is installed.</summary>
[Dll("winmm.dll")]
public static class mciSendCommandA
{
    public static uint Call(uint id, uint msg, uint p1, uint p2) => msg is 0x804 or 0x808 or 0x809 ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;
}
