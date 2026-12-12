using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Waits for objects or for a message in the queue.</summary>
[Dll("user32.dll")]
public static class MsgWaitForMultipleObjects
{
    public static uint Call(uint count, uint handles, bool waitAll, uint ms, uint wakeMask) => MsgWaitForMultipleObjectsEx.Call(count, handles, ms, wakeMask, waitAll ? 1u : 0u);
}
