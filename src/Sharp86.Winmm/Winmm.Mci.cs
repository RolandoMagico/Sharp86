using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>winmm.dll: the media control interface.</content>
public static partial class Winmm
{
    /// <summary>Executes an MCI command string. Stub: no MCI devices are installed.</summary>
    [Export]
    public static bool mciExecute(uint command)
    {
        Trace($"mciExecute(\"{A(command)}\") – no MCI devices installed");
        return false;
    }

    /// <summary>Stub: no MCI device.</summary>
    [Export]
    public static uint mciGetCreatorTask(uint id) => 0;

    /// <summary>Returns the ID of an open MCI device. Stub: none is open.</summary>
    [Export]
    public static uint mciGetDeviceIDA(uint name) => 0;

    /// <summary>Returns the ID of an open MCI device. Stub: none is open.</summary>
    [Export]
    public static uint mciGetDeviceIDW(uint name) => 0;

    /// <summary>Returns the description of an MCI error code.</summary>
    [Export]
    public static bool mciGetErrorStringA(uint error, uint text, uint size) => ErrorTextOut(error, text, size, false) == MMSYSERR_NOERROR;

    /// <summary>Returns the description of an MCI error code.</summary>
    [Export]
    public static bool mciGetErrorStringW(uint error, uint text, uint size) => ErrorTextOut(error, text, size, true) == MMSYSERR_NOERROR;

    /// <summary>Stub: no yield procedure.</summary>
    [Export]
    public static uint mciGetYieldProc(uint id, uint pData) => 0;

    /// <summary>Sends an MCI command message. Stub: MCI_CLOSE/STOP/PAUSE succeed, everything else reports that no device is installed.</summary>
    [Export]
    public static uint mciSendCommandA(uint id, uint msg, uint p1, uint p2) => msg is 0x804 or 0x808 or 0x809 ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;

    /// <summary>Sends an MCI command message. Stub: MCI_CLOSE/STOP/PAUSE succeed, everything else reports that no device is installed.</summary>
    [Export]
    public static uint mciSendCommandW(uint id, uint msg, uint p1, uint p2) => msg is 0x804 or 0x808 or 0x809 ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;

    /// <summary>Sends an MCI command string. Stub: no MCI devices are installed (CD audio, MIDI, video).</summary>
    [Export]
    public static uint mciSendStringA(uint command, uint ret, uint retLen, uint hwnd)
    {
        string cmd = A(command).Trim();
        Trace($"mciSendString(\"{cmd}\")");
        if (ret != 0 && retLen > 0)
        {
            M.Write8(ret, 0);
        }

        // Closing/stopping always "works"; opening a device fails because none is installed
        string verb = cmd.Split(' ', 2)[0].ToLowerInvariant();
        return verb is "close" or "stop" or "pause" ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;
    }

    /// <summary>Sends an MCI command string. Stub: no MCI devices are installed (CD audio, MIDI, video).</summary>
    [Export]
    public static uint mciSendStringW(uint command, uint ret, uint retLen, uint hwnd)
    {
        string cmd = U(command).Trim();
        Trace($"mciSendString(\"{cmd}\")");
        if (ret != 0 && retLen > 0)
        {
            M.Write16(ret, 0);
        }

        // Closing/stopping always "works"; opening a device fails because none is installed
        string verb = cmd.Split(' ', 2)[0].ToLowerInvariant();
        return verb is "close" or "stop" or "pause" ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;
    }

    /// <summary>Stub: no MCI device.</summary>
    [Export]
    public static bool mciSetYieldProc(uint id, uint proc, uint data) => false;
}
