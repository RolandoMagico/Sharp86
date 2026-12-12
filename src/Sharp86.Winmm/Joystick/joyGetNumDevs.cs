using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the number of joysticks the driver supports (16, as on Windows); none is connected.</summary>
[Dll("winmm.dll")]
public static class joyGetNumDevs
{
    public static uint Call() => 16;
}
