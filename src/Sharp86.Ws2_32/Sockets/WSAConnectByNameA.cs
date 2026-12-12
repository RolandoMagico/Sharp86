using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Connects to a host by name. Stub: returns FALSE.</summary>
[Dll("ws2_32.dll")]
public static class WSAConnectByNameA
{
    public static bool Call(uint s, uint node, uint service, uint localLen, uint local, uint remoteLen, uint remote, uint timeout, uint reserved) => FailB(WSAENOTSOCK);
}
