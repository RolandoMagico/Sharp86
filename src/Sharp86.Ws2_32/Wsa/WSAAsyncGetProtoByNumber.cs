using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Asynchronous getprotobynumber. Stub: returns 0 (failure).</summary>
[Dll("ws2_32.dll"), Ordinal(104)]
public static class WSAAsyncGetProtoByNumber
{
    public static uint Call(uint hwnd, uint msg, int number, uint buf, int bufLen) => FailNull(WSAENETDOWN);
}
