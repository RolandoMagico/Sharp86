using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Waits until a message is available.</summary>
[Dll("user32.dll")]
public static class WaitMessage
{
    public static bool Call()
    {
        WaitMessageCore(0, 0, 0, remove: false);
        return true;
    }
}
