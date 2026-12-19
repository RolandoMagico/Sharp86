using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>winmm.dll: mixer and auxiliary devices.</summary>
public static partial class Winmm
{
    /// <summary>Stub: there is no auxiliary audio device.</summary>
    [Export]
    public static uint auxGetDevCapsA(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no auxiliary audio device.</summary>
    [Export]
    public static uint auxGetDevCapsW(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Returns the number of auxiliary audio devices. Stub: none.</summary>
    [Export]
    public static uint auxGetNumDevs() => 0;

    /// <summary>Stub: there is no auxiliary audio device.</summary>
    [Export]
    public static uint auxGetVolume(uint id, uint pVolume) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no auxiliary audio device.</summary>
    [Export]
    public static uint auxOutMessage(uint id, uint msg, uint p1, uint p2) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no auxiliary audio device.</summary>
    [Export]
    public static uint auxSetVolume(uint id, uint volume) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerClose(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetControlDetailsA(uint h, uint pmcd, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetControlDetailsW(uint h, uint pmcd, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetDevCapsA(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetDevCapsW(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetID(uint h, uint pId, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetLineControlsA(uint h, uint pmlc, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetLineControlsW(uint h, uint pmlc, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetLineInfoA(uint h, uint pml, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerGetLineInfoW(uint h, uint pml, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Returns the number of mixer devices. Stub: none.</summary>
    [Export]
    public static uint mixerGetNumDevs() => 0;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerMessage(uint h, uint msg, uint p1, uint p2) => MMSYSERR_INVALHANDLE;

    /// <summary>Opens a mixer. Stub: there is none.</summary>
    [Export]
    public static uint mixerOpen(uint phmx, uint id, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no mixer device.</summary>
    [Export]
    public static uint mixerSetControlDetails(uint h, uint pmcd, uint flags) => MMSYSERR_INVALHANDLE;
}
