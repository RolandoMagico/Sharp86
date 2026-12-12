using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous gethostbyaddr. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetHostByAddr, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(102)]
public static class WSAAsyncGetHostByAddr
{
    public static uint Call(uint hwnd, uint msg, uint addr, int len, int type, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetHostByAddr.Call(hwnd, msg, addr, len, type, buf, bufLen);
}
