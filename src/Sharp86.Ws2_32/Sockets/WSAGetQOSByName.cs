using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns quality-of-service parameters. Stub: returns FALSE.</summary>
[Dll("ws2_32.dll")]
public static class WSAGetQOSByName
{
    public static bool Call(uint s, uint name, uint qos) => FailB(WSAENOTSOCK);
}
