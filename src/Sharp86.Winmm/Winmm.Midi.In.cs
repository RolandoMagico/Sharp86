using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>winmm.dll: MIDI input (no devices).</content>
public static partial class Winmm
{
    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiConnect(uint hIn, uint hOut, uint reserved) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiDisconnect(uint hIn, uint hOut, uint reserved) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInAddBuffer(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInClose(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>midiInGetDevCapsA, midiInGetDevCapsW: stub: there is no MIDI input device.</summary>
    [ExportAnsiAndWide]
    public static uint midiInGetDevCaps(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>midiInGetErrorTextA, midiInGetErrorTextW: returns the description of a MIDI error code.</summary>
    [ExportAnsiAndWide]
    public static uint midiInGetErrorText(uint error, uint text, uint size, bool wide) => ErrorTextOut(error, text, size, wide);

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInGetID(uint h, uint pId) => MMSYSERR_INVALHANDLE;

    /// <summary>Returns the number of MIDI input devices. Stub: none.</summary>
    [Export]
    public static uint midiInGetNumDevs() => 0;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInMessage(uint h, uint msg, uint p1, uint p2) => MMSYSERR_INVALHANDLE;

    /// <summary>Opens a MIDI input device. Stub: there is none.</summary>
    [Export]
    public static uint midiInOpen(uint phmi, uint id, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInPrepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInReset(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInStart(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInStop(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiInUnprepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;
}
