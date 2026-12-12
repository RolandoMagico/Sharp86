using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the state of all keys (from the host window's input).</summary>
[Dll("user32.dll")]
public static class GetKeyboardState
{
    public static bool Call(uint p)
    {
        M.Write(p, KeyStates);
        return true;
    }
}
