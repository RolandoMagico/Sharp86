using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Creates a socket. Stub: the network is reported as down (WSAENETDOWN), returns INVALID_SOCKET.</summary>
[Dll("ws2_32.dll"), Ordinal(23)]
public static class socket
{
    public static uint Call(int af, int type, int protocol)
    {
        Trace($"socket(af={af}, type={type}, protocol={protocol}) -> INVALID_SOCKET (network not available)");
        return FailSocket(WSAENETDOWN);
    }
}
