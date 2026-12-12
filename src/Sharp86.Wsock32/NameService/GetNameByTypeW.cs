using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Returns the name of a service type. Stub: returns SOCKET_ERROR.</summary>
[Dll("wsock32.dll"), Ordinal(1116)]
public static class GetNameByTypeW
{
    public static int Call(uint serviceType, uint serviceName, int nameLength) => SocketError(WSANO_DATA);
}
