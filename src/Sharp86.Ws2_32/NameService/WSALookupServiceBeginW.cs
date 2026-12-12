using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Starts a name service query. Stub: no name service provider is available.</summary>
[Dll("ws2_32.dll")]
public static class WSALookupServiceBeginW
{
    public static int Call(uint restrictions, uint flags, uint pLookup) => SocketError(WSASERVICE_NOT_FOUND);
}
