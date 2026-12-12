using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Asynchronous getservbyport. Stub: returns 0 (failure).</summary>
[Dll("ws2_32.dll"), Ordinal(106)]
public static class WSAAsyncGetServByPort
{
    public static uint Call(uint hwnd, uint msg, int port, uint proto, uint buf, int bufLen) => FailNull(WSAENETDOWN);
}
