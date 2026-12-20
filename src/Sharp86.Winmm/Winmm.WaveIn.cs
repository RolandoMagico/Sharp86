using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>winmm.dll: wave input (no devices).</content>
public static partial class Winmm
{
    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInAddBuffer(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInClose(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>waveInGetDevCapsA, waveInGetDevCapsW: stub: there is no recording device.</summary>
    [ExportAnsiAndWide]
    public static uint waveInGetDevCaps(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>waveInGetErrorTextA, waveInGetErrorTextW: returns the description of a waveIn error code.</summary>
    [ExportAnsiAndWide]
    public static uint waveInGetErrorText(uint error, uint text, uint size, bool wide) => ErrorTextOut(error, text, size, wide);

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInGetID(uint h, uint pId) => MMSYSERR_INVALHANDLE;

    /// <summary>Returns the number of wave input devices. Stub: there is no recording device.</summary>
    [Export]
    public static uint waveInGetNumDevs() => 0;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInGetPosition(uint h, uint pmmt, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInMessage(uint h, uint msg, uint p1, uint p2) => MMSYSERR_INVALHANDLE;

    /// <summary>Opens a recording device. Stub: there is none.</summary>
    [Export]
    public static uint waveInOpen(uint phwi, uint id, uint pwfx, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInPrepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInReset(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInStart(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInStop(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no recording device can be open.</summary>
    [Export]
    public static uint waveInUnprepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;
}
