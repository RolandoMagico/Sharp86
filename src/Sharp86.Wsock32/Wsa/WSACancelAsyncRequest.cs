using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Cancels an asynchronous request. Stub: returns SOCKET_ERROR. Forwards to ws2_32!WSACancelAsyncRequest, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(108)]
public static class WSACancelAsyncRequest
{
    public static int Call(uint handle) => Sharp86.Ws2_32.WSACancelAsyncRequest.Call(handle);
}
