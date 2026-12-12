using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous getservbyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetServByName, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(107)]
public static class WSAAsyncGetServByName
{
    public static uint Call(uint hwnd, uint msg, uint name, uint proto, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetServByName.Call(hwnd, msg, name, proto, buf, bufLen);
}
