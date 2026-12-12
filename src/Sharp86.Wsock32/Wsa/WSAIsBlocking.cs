using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Reports whether a blocking call is in progress (WinSock 1.1). Always FALSE. Forwards to ws2_32!WSAIsBlocking, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(114)]
public static class WSAIsBlocking
{
    public static bool Call() => Sharp86.Ws2_32.WSAIsBlocking.Call();
}
