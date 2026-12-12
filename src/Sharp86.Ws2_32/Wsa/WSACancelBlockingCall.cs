using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Cancels a blocking call (WinSock 1.1).</summary>
[Dll("ws2_32.dll"), Ordinal(113)]
public static class WSACancelBlockingCall
{
    public static int Call() => 0;
}
