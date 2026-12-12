using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Closes an event object.</summary>
[Dll("ws2_32.dll")]
public static class WSACloseEvent
{
    public static bool Call(uint ev) => E.Handles.Close(ev) || FailB(WSA_INVALID_HANDLE);
}
