using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Initializes WinSock. Succeeds (reports version up to 2.2) so that programs can start; the network itself is not available. Forwards to ws2_32!WSAStartup, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(115)]
public static class WSAStartup
{
    public static int Call(uint versionRequested, uint data) => Sharp86.Ws2_32.WSAStartup.Call(versionRequested, data);
}
