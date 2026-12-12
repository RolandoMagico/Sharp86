using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no joystick is connected.</summary>
[Dll("winmm.dll")]
public static class joySetCapture
{
    public static uint Call(uint hwnd, uint id, uint period, bool changed) => JOYERR_UNPLUGGED;
}
