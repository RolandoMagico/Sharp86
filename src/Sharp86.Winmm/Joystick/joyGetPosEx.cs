using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Reads a joystick. Stub: no joystick is connected (JOYERR_UNPLUGGED).</summary>
[Dll("winmm.dll")]
public static class joyGetPosEx
{
    public static uint Call(uint id, uint pji) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;
}
