using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Sets the host name. Stub: returns SOCKET_ERROR (WSAEACCES).</summary>
[Dll("wsock32.dll"), Ordinal(1105)]
public static class sethostname
{
    public static int Call(uint name, int len) => SocketError(WSAEACCES);
}
