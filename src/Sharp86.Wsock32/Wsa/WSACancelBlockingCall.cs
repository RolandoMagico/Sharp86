using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Cancels a blocking call (WinSock 1.1). Forwards to ws2_32!WSACancelBlockingCall, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(113)]
public static class WSACancelBlockingCall
{
    public static int Call() => Sharp86.Ws2_32.WSACancelBlockingCall.Call();
}
