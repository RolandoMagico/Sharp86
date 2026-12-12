using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous getprotobyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetProtoByName, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(105)]
public static class WSAAsyncGetProtoByName
{
    public static uint Call(uint hwnd, uint msg, uint name, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetProtoByName.Call(hwnd, msg, name, buf, bufLen);
}
