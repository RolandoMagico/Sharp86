using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Resets an event object.</summary>
[Dll("ws2_32.dll")]
public static class WSAResetEvent
{
    public static bool Call(uint ev)
    {
        if (E.Handles.Get(ev) is not EventObject e) return FailB(WSA_INVALID_HANDLE);
        e.Signaled = false;
        return true;
    }
}
