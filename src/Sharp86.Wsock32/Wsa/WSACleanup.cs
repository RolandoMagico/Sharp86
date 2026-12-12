using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Terminates the use of WinSock. Forwards to ws2_32!WSACleanup, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(116)]
public static class WSACleanup
{
    public static int Call() => Sharp86.Ws2_32.WSACleanup.Call();
}
