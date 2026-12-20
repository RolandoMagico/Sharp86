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

    /// <summary>mciGetDeviceIDA, mciGetDeviceIDW: returns the ID of an open MCI device. Stub: none is open.</summary>
    [ExportAnsiAndWide]
    public static uint mciGetDeviceID(uint name) => 0;

    /// <summary>mciGetErrorStringA, mciGetErrorStringW: returns the description of an MCI error code.</summary>
    [ExportAnsiAndWide]
    public static bool mciGetErrorString(uint error, uint text, uint size, bool wide) => ErrorTextOut(error, text, size, wide) == MMSYSERR_NOERROR;

    /// <summary>Stub: no yield procedure.</summary>
    [Export]
    public static uint mciGetYieldProc(uint id, uint pData) => 0;

    /// <summary>mciSendCommandA, mciSendCommandW: sends an MCI command message. Stub: MCI_CLOSE/STOP/PAUSE succeed, everything else reports that no device is installed.</summary>
    [ExportAnsiAndWide]
    public static uint mciSendCommand(uint id, uint msg, uint p1, uint p2) => msg is 0x804 or 0x808 or 0x809 ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;

    /// <summary>mciSendStringA, mciSendStringW: sends an MCI command string. Stub: no MCI devices are installed (CD audio, MIDI, video).</summary>
    [ExportAnsiAndWide]
    public static uint mciSendString(uint command, uint ret, uint retLen, uint hwnd, bool wide)
    {
        string cmd = Utf16OrAnsi(command, wide).Trim();
        Trace($"mciSendString(\"{cmd}\")");
        if (ret != 0 && retLen > 0)
        {
            WriteString(ret, string.Empty, wide);
        }

        // Closing/stopping always "works"; opening a device fails because none is installed
        string verb = cmd.Split(' ', 2)[0].ToLowerInvariant();
        return verb is "close" or "stop" or "pause" ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;
    }

    /// <summary>Stub: no MCI device.</summary>
    [Export]
    public static bool mciSetYieldProc(uint id, uint proc, uint data) => false;
}
