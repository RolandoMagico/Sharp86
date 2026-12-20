using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>winmm.dll: joysticks (none).</content>
public static partial class Winmm
{
    /// <summary>Notifies the driver about a configuration change.</summary>
    [Export]
    public static uint joyConfigChanged(uint flags) => MMSYSERR_NOERROR;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joyGetDevCapsA(uint id, uint caps, uint size) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joyGetDevCapsW(uint id, uint caps, uint size) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;

    /// <summary>Returns the number of joysticks the driver supports (16, as on Windows); none is connected.</summary>
    [Export]
    public static uint joyGetNumDevs() => 16;

    /// <summary>Reads a joystick. Stub: no joystick is connected (JOYERR_UNPLUGGED).</summary>
    [Export]
    public static uint joyGetPos(uint id, uint pji) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;

    /// <summary>Reads a joystick. Stub: no joystick is connected (JOYERR_UNPLUGGED).</summary>
    [Export]
    public static uint joyGetPosEx(uint id, uint pji) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joyGetThreshold(uint id, uint pThreshold) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joyReleaseCapture(uint id) => JOYERR_NOCANDO;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joySetCapture(uint hwnd, uint id, uint period, bool changed) => JOYERR_UNPLUGGED;

    /// <summary>Stub: no joystick is connected.</summary>
    [Export]
    public static uint joySetThreshold(uint id, uint threshold) => id < 16 ? JOYERR_UNPLUGGED : JOYERR_PARMS;
}
