using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Creates a socket (WinSock 2). Stub: the network is reported as down (WSAENETDOWN).</summary>
[Dll("ws2_32.dll")]
public static class WSASocketA
{
    public static uint Call(int af, int type, int protocol, uint protocolInfo, uint group, uint flags)
    {
        Trace($"WSASocket(af={af}, type={type}, protocol={protocol}) -> INVALID_SOCKET (network not available)");
        return FailSocket(WSAENETDOWN);
    }
}
