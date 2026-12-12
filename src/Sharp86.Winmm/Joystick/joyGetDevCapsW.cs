using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no joystick is connected.</summary>
[Dll("winmm.dll")]
public static class joyGetDevCapsW
{
    public static uint Call(uint id, uint caps, uint size) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;
}
