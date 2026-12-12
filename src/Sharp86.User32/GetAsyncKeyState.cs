using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Returns whether a key (or mouse button) is down right now (bit 15) and whether it was pressed since the last call (bit 0).</summary>
[Dll("user32.dll")]
public static class GetAsyncKeyState
{
    public static int Call(int vk) => AsyncKeyState(vk);
}
