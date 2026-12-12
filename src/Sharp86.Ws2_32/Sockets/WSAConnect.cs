using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Connects a socket (WinSock 2). Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll")]
public static class WSAConnect
{
    public static int Call(uint s, uint name, int nameLen, uint callerData, uint calleeData, uint sqos, uint gqos) => SocketError(WSAENOTSOCK);
}
