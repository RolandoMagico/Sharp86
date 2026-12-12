using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous gethostbyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetHostByName, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(103)]
public static class WSAAsyncGetHostByName
{
    public static uint Call(uint hwnd, uint msg, uint name, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetHostByName.Call(hwnd, msg, name, buf, bufLen);
}
