using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns the next name service result. Stub: there are none.</summary>
[Dll("ws2_32.dll")]
public static class WSALookupServiceNextW
{
    public static int Call(uint lookup, uint flags, uint pLength, uint results) => SocketError(WSA_E_NO_MORE);
}
