using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Unregisters a hot key.</summary>
[Dll("user32.dll")]
public static class UnregisterHotKey
{
    public static bool Call(uint hwnd, int id) => true;
}
