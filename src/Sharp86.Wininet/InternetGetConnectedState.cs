using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Reports whether the computer is online (no).</summary>
[Dll("wininet.dll")]
public static class InternetGetConnectedState
{
    public static bool Call(uint pFlags, uint reserved)
    {
        if (pFlags != 0) M.Write32(pFlags, 0x20); // INTERNET_CONNECTION_OFFLINE
        return false;
    }
}
