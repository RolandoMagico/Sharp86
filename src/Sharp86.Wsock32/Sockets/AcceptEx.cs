using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Accepts a connection and receives the first block of data. Stub: returns FALSE.</summary>
[Dll("wsock32.dll"), Ordinal(1141)]
public static class AcceptEx
{
    public static bool Call(uint listenSocket, uint acceptSocket, uint buf, uint recvLen, uint localLen, uint remoteLen, uint bytesReceived, uint overlapped) => FailB(WSAENOTSOCK);
}
