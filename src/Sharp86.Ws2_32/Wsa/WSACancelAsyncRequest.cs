using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Cancels an asynchronous request. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(108)]
public static class WSACancelAsyncRequest
{
    public static int Call(uint handle) => SocketError(WSAEINVAL);
}
