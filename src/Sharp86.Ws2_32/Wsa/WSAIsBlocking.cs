using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Reports whether a blocking call is in progress (WinSock 1.1). Always FALSE.</summary>
[Dll("ws2_32.dll"), Ordinal(114)]
public static class WSAIsBlocking
{
    public static bool Call() => false;
}
