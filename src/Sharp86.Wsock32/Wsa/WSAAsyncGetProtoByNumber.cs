using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Asynchronous getprotobynumber. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetProtoByNumber, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(104)]
public static class WSAAsyncGetProtoByNumber
{
    public static uint Call(uint hwnd, uint msg, int number, uint buf, int bufLen) => Sharp86.Ws2_32.WSAAsyncGetProtoByNumber.Call(hwnd, msg, number, buf, bufLen);
}
