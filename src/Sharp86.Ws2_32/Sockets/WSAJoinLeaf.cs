using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Joins a multipoint session. Stub: returns INVALID_SOCKET.</summary>
[Dll("ws2_32.dll")]
public static class WSAJoinLeaf
{
    public static uint Call(uint s, uint name, int nameLen, uint callerData, uint calleeData, uint sqos, uint gqos, uint flags) => FailSocket(WSAENOTSOCK);
}
