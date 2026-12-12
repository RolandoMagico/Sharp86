using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Enumerates the installed protocols. Forwards to ws2_32!WSAEnumProtocolsW.</summary>
[Dll("wsock32.dll"), Ordinal(1112)]
public static class EnumProtocolsW
{
    public static int Call(uint protocols, uint buffer, uint bufferLength) => Sharp86.Ws2_32.WSAEnumProtocolsW.Call(protocols, buffer, bufferLength);
}
