using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Executes an MCI command string. Stub: no MCI devices are installed.</summary>
[Dll("winmm.dll")]
public static class mciExecute
{
    public static bool Call(uint command)
    {
        Trace($"mciExecute(\"{A(command)}\") – no MCI devices installed");
        return false;
    }
}
