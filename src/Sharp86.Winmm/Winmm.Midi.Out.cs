using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>winmm.dll: MIDI output and streams (no devices).</content>
public static partial class Winmm
{
    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutCacheDrumPatches(uint h, uint patch, uint keys, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutCachePatches(uint h, uint bank, uint patches, uint flags) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutClose(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: there is no MIDI output device.</summary>
    [Export]
    public static uint midiOutGetDevCapsA(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: there is no MIDI output device.</summary>
    [Export]
    public static uint midiOutGetDevCapsW(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;

    /// <summary>Returns the description of a MIDI error code.</summary>
    [Export]
    public static uint midiOutGetErrorTextA(uint error, uint text, uint size) => ErrorTextOut(error, text, size, false);

    /// <summary>Returns the description of a MIDI error code.</summary>
    [Export]
    public static uint midiOutGetErrorTextW(uint error, uint text, uint size) => ErrorTextOut(error, text, size, true);

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutGetID(uint h, uint pId) => MMSYSERR_INVALHANDLE;

    /// <summary>Returns the number of MIDI output devices. Stub: none.</summary>
    [Export]
    public static uint midiOutGetNumDevs() => 0;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutGetVolume(uint h, uint pVolume) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutLongMsg(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutMessage(uint h, uint msg, uint p1, uint p2) => MMSYSERR_INVALHANDLE;

    /// <summary>Opens a MIDI output device. Stub: there is none.</summary>
    [Export]
    public static uint midiOutOpen(uint phmo, uint id, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutPrepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutReset(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutSetVolume(uint h, uint volume) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutShortMsg(uint h, uint msg) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiOutUnprepareHeader(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamClose(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Opens a MIDI stream. Stub: there is no MIDI device.</summary>
    [Export]
    public static uint midiStreamOpen(uint phms, uint pId, uint cMidi, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamOut(uint h, uint hdr, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamPause(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamPosition(uint h, uint pmmt, uint size) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamProperty(uint h, uint data, uint property) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamRestart(uint h) => MMSYSERR_INVALHANDLE;

    /// <summary>Stub: no MIDI device can be open.</summary>
    [Export]
    public static uint midiStreamStop(uint h) => MMSYSERR_INVALHANDLE;
}
