using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Sends an MCI command string. Stub: no MCI devices are installed (CD audio, MIDI, video).</summary>
[Dll("winmm.dll")]
public static class mciSendStringW
{
    public static uint Call(uint command, uint ret, uint retLen, uint hwnd)
    {
        string cmd = U(command).Trim();
        Trace($"mciSendString(\"{cmd}\")");
        if (ret != 0 && retLen > 0) M.Write16(ret, 0);
        // Closing/stopping always "works"; opening a device fails because none is installed
        string verb = cmd.Split(' ', 2)[0].ToLowerInvariant();
        return verb is "close" or "stop" or "pause" ? MMSYSERR_NOERROR : MCIERR_DEVICE_NOT_INSTALLED;
    }
}
