using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Resolves a service address. Stub: returns SOCKET_ERROR.</summary>
[Dll("wsock32.dll"), Ordinal(1109)]
public static class GetAddressByNameA
{
    public static int Call(uint nameSpace, uint serviceType, uint serviceName, uint protocols, uint resolution, uint asyncInfo, uint csaddrBuffer, uint bufferLength, uint aliasBuffer, uint aliasBufferLength) => SocketError(WSAENETDOWN);
}
