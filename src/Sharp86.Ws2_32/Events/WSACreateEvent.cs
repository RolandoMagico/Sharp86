using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Creates a manual-reset event object (real).</summary>
[Dll("ws2_32.dll")]
public static class WSACreateEvent
{
    public static uint Call() => E.Handles.Add(new EventObject { ManualReset = true });
}
