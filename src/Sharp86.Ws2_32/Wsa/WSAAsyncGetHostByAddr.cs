using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Asynchronous gethostbyaddr. Stub: returns 0 (failure).</summary>
[Dll("ws2_32.dll"), Ordinal(102)]
public static class WSAAsyncGetHostByAddr
{
    public static uint Call(uint hwnd, uint msg, uint addr, int len, int type, uint buf, int bufLen) => FailNull(WSAENETDOWN);
}
