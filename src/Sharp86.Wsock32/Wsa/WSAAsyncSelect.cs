using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Requests window messages for socket events. Stub: returns SOCKET_ERROR. Forwards to ws2_32!WSAAsyncSelect, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(101)]
public static class WSAAsyncSelect
{
    public static int Call(uint s, uint hwnd, uint msg, int events) => Sharp86.Ws2_32.WSAAsyncSelect.Call(s, hwnd, msg, events);
}
