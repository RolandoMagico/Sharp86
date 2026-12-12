using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Returns the last WinSock error (the thread's last error value, as on Windows). Forwards to ws2_32!WSAGetLastError, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(111)]
public static class WSAGetLastError
{
    public static uint Call() => Sharp86.Ws2_32.WSAGetLastError.Call();
}
