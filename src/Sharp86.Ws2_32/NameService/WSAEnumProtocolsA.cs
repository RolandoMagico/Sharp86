using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Enumerates the installed transport protocols. Stub: none are installed, returns 0.</summary>
[Dll("ws2_32.dll")]
public static class WSAEnumProtocolsA
{
    public static int Call(uint protocols, uint buffer, uint pLength)
    {
        if (pLength == 0) return SocketError(WSAEFAULT);
        M.Write32(pLength, 0);
        return 0;
    }
}
