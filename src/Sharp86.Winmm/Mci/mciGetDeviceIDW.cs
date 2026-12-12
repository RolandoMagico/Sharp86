using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the ID of an open MCI device. Stub: none is open.</summary>
[Dll("winmm.dll")]
public static class mciGetDeviceIDW
{
    public static uint Call(uint name) => 0;
}
