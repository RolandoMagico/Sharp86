using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Queries a service. Stub: returns SOCKET_ERROR.</summary>
[Dll("wsock32.dll"), Ordinal(1119)]
public static class GetServiceA
{
    public static int Call(uint nameSpace, uint guid, uint serviceName, uint properties, uint buffer, uint bufferSize, uint asyncInfo) => SocketError(WSANO_DATA);
}
