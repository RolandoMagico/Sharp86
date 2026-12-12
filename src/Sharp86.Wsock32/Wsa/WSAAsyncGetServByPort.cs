using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous getservbyport. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetServByPort, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(106)]
public static class WSAAsyncGetServByPort
{
    public static uint Call(uint hwnd, uint msg, int port, uint proto, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetServByPort.Call(hwnd, msg, port, proto, buf, bufLen);
}
