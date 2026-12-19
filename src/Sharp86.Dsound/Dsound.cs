using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll (DirectSound: COM objects, software mixer): constants, COM interface definitions and exported functions.</summary>
[Dll(Dll)]
public static partial class Dsound
{
    public const string Dll = "dsound.dll";

    // HRESULTs
    public const uint DS_OK = 0;
    public const uint S_FALSE = 1;
    public const uint DSERR_INVALIDPARAM = 0x80070057;
    public const uint DSERR_NODRIVER = 0x88780078;
    public const uint DSERR_BADFORMAT = 0x88780064;
    public const uint DSERR_INVALIDCALL = 0x88780032;
    public const uint DSERR_CONTROLUNAVAIL = 0x8878001E;
    public const uint DSERR_NOAGGREGATION = 0x80040110;
    public const uint DSERR_ALREADYINITIALIZED = 0x887800AA;
    public const uint DSERR_UNSUPPORTED = 0x80004001;
    public const uint DSERR_OUTOFMEMORY = 0x8007000E;
    public const uint DSERR_GENERIC = 0x80004005;
    public const uint CLASS_E_CLASSNOTAVAILABLE = 0x80040111;

    // Buffer flags (DSBCAPS_*)
    public const uint DSBCAPS_PRIMARYBUFFER = 0x1;
    public const uint DSBCAPS_STATIC = 0x2;
    public const uint DSBCAPS_LOCSOFTWARE = 0x8;
    public const uint DSBCAPS_CTRL3D = 0x10;
    public const uint DSBCAPS_CTRLFREQUENCY = 0x20;
    public const uint DSBCAPS_CTRLPAN = 0x40;
    public const uint DSBCAPS_CTRLVOLUME = 0x80;
    public const uint DSBCAPS_CTRLPOSITIONNOTIFY = 0x100;
    public const uint DSBSTATUS_PLAYING = 1;
    public const uint DSBSTATUS_LOOPING = 4;
    public const uint DSBSTATUS_LOCSOFTWARE = 0x10;
    public const uint DSBPLAY_LOOPING = 1;
    public const uint DSBLOCK_FROMWRITECURSOR = 1;
    public const uint DSBLOCK_ENTIREBUFFER = 2;
    public const uint DSBPN_OFFSETSTOP = 0xFFFFFFFF;
    public const int DSBVOLUME_MIN = -10000;
    public const int DSBVOLUME_MAX = 0;
    public const int DSBPAN_LEFT = -10000;
    public const int DSBPAN_RIGHT = 10000;
    public const uint DSBFREQUENCY_MIN = 100;
    public const uint DSBFREQUENCY_MAX = 200000;

    /// <summary>GUID reported for the (single) sound device.</summary>
    public static readonly Guid DeviceGuid = new("5348ac86-0000-4d53-8a00-536861727038");

    // ------------------------------------------------------------------ COM interfaces

    private static readonly string[] IDirectSoundMethods = [
        "QueryInterface", "AddRef", "Release", "CreateSoundBuffer", "GetCaps",
        "DuplicateSoundBuffer", "SetCooperativeLevel", "Compact", "GetSpeakerConfig", "SetSpeakerConfig", "Initialize",
    ];

    private static readonly string[] IDirectSoundBufferMethods = [
        "QueryInterface", "AddRef", "Release", "GetCaps", "GetCurrentPosition",
        "GetFormat", "GetVolume", "GetPan", "GetFrequency", "GetStatus", "Initialize", "Lock", "Play", "SetCurrentPosition",
        "SetFormat", "SetVolume", "SetPan", "SetFrequency", "Stop", "Unlock", "Restore",
    ];

    public static readonly ComInterface IDirectSound = new("IDirectSound", Dll, new("279AFA83-4981-11CE-A521-0020AF0BE560"), IDirectSoundMethods);
    public static readonly ComInterface IDirectSound8 = new("IDirectSound8", Dll, new("C50A7E93-F395-4834-9EF6-7FA99DE50966"), [.. IDirectSoundMethods, "VerifyCertification"]);
    public static readonly ComInterface IDirectSoundBuffer = new("IDirectSoundBuffer", Dll, new("279AFA85-4981-11CE-A521-0020AF0BE560"), IDirectSoundBufferMethods);
    public static readonly ComInterface IDirectSoundBuffer8 = new("IDirectSoundBuffer8", Dll, new("6825A449-7524-4D82-920F-50E36AB3AB1E"), [.. IDirectSoundBufferMethods, "SetFX", "AcquireResources", "GetObjectInPath"]);
    public static readonly ComInterface IDirectSoundNotify = new("IDirectSoundNotify", Dll, new("B0210783-89CD-11D0-AF08-00A0C925CD16"), ["QueryInterface", "AddRef", "Release", "SetNotificationPositions"]);
    public static readonly ComInterface IDirectSound3DListener = new(
        "IDirectSound3DListener",
        Dll,
        new("279AFA84-4981-11CE-A521-0020AF0BE560"),
        [
            "QueryInterface", "AddRef", "Release", "GetAllParameters", "GetDistanceFactor", "GetDopplerFactor", "GetOrientation", "GetPosition",
            "GetRolloffFactor", "GetVelocity", "SetAllParameters", "SetDistanceFactor", "SetDopplerFactor", "SetOrientation", "SetPosition",
            "SetRolloffFactor", "SetVelocity", "CommitDeferredSettings",
        ]);

    public static readonly ComInterface IDirectSound3DBuffer = new(
        "IDirectSound3DBuffer",
        Dll,
        new("279AFA86-4981-11CE-A521-0020AF0BE560"),
        [
            "QueryInterface", "AddRef", "Release", "GetAllParameters", "GetConeAngles", "GetConeOrientation", "GetConeOutsideVolume",
            "GetMaxDistance", "GetMinDistance", "GetMode", "GetPosition", "GetVelocity", "SetAllParameters", "SetConeAngles",
            "SetConeOrientation", "SetConeOutsideVolume", "SetMaxDistance", "SetMinDistance", "SetMode", "SetPosition", "SetVelocity",
        ]);

    private static readonly ComInterface[] All = [IDirectSound, IDirectSound8, IDirectSoundBuffer, IDirectSoundBuffer8, IDirectSoundNotify, IDirectSound3DListener, IDirectSound3DBuffer];

    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[dsound] " + message);
        }
    }

    public static void DefineInterfaces()
    {
        foreach (var i in All)
        {
            E.Com.Define(i);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Creates a capture device. Stub: there is no recording device.</summary>
    [Export]
    [Ordinal(6)]
    public static uint DirectSoundCaptureCreate(uint guid, uint ppDsc, uint outer)
    {
        if (ppDsc != 0)
        {
            M.Write32(ppDsc, 0);
        }

        return DSERR_NODRIVER;
    }

    /// <summary>Creates a capture device. Stub: there is no recording device.</summary>
    [Export]
    [Ordinal(12)]
    public static uint DirectSoundCaptureCreate8(uint guid, uint ppDsc, uint outer)
    {
        if (ppDsc != 0)
        {
            M.Write32(ppDsc, 0);
        }

        return DSERR_NODRIVER;
    }

    /// <summary>Enumerates capture devices. Stub: there are none.</summary>
    [Export]
    [Ordinal(7)]
    public static uint DirectSoundCaptureEnumerateA(uint callback, uint context) => DS_OK;

    /// <summary>Enumerates capture devices. Stub: there are none.</summary>
    [Export]
    [Ordinal(8)]
    public static uint DirectSoundCaptureEnumerateW(uint callback, uint context) => DS_OK;

    /// <summary>Creates the DirectSound device object (IDirectSound).</summary>
    [Export]
    [Ordinal(1)]
    public static uint DirectSoundCreate(uint guid, uint ppDs, uint outer) => CreateDevice(guid, ppDs, outer, false);

    /// <summary>Creates the DirectSound 8 device object (IDirectSound8).</summary>
    [Export]
    [Ordinal(11)]
    public static uint DirectSoundCreate8(uint guid, uint ppDs, uint outer) => CreateDevice(guid, ppDs, outer, true);

    /// <summary>Enumerates the output devices: "Primary Sound Driver" and the Sharp86 device.</summary>
    [Export]
    [Ordinal(2)]
    public static uint DirectSoundEnumerateA(uint callback, uint context) => Enumerate(callback, context, false);

    /// <summary>Enumerates the output devices: "Primary Sound Driver" and the Sharp86 device.</summary>
    [Export]
    [Ordinal(3)]
    public static uint DirectSoundEnumerateW(uint callback, uint context) => Enumerate(callback, context, true);

    /// <summary>Creates a full-duplex device. Stub: there is no recording device.</summary>
    [Export]
    [Ordinal(10)]
    public static uint DirectSoundFullDuplexCreate(uint captureGuid, uint renderGuid, uint captureDesc, uint renderDesc, uint hwnd, uint level, uint ppFullDuplex, uint ppCapture, uint ppRender, uint outer)
    {
        foreach (var p in new[] { ppFullDuplex, ppCapture, ppRender })
        {
            if (p != 0)
            {
                M.Write32(p, 0);
            }
        }

        return DSERR_NODRIVER;
    }

    /// <summary>COM: the DLL stays loaded.</summary>
    [Export]
    [Ordinal(4)]
    public static uint DllCanUnloadNow() => S_FALSE;

    /// <summary>COM class factory (CoCreateInstance). Not supported yet; use DirectSoundCreate.</summary>
    [Export]
    [Ordinal(5)]
    public static uint DllGetClassObject(uint clsid, uint iid, uint ppv)
    {
        if (ppv != 0)
        {
            M.Write32(ppv, 0);
        }

        return CLASS_E_CLASSNOTAVAILABLE;
    }

    /// <summary>Maps a default device GUID to the actual device GUID.</summary>
    [Export]
    [Ordinal(9)]
    public static uint GetDeviceID(uint src, uint dest)
    {
        if (dest == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        Sharp86.Runtime.ComRegistry.WriteGuid(dest, DeviceGuid);
        return DS_OK;
    }
}
