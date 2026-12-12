using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Returns the GUID of a service type. Stub: returns SOCKET_ERROR.</summary>
[Dll("wsock32.dll"), Ordinal(1113)]
public static class GetTypeByNameA
{
    public static int Call(uint serviceName, uint serviceType) => SocketError(WSANO_DATA);
}
