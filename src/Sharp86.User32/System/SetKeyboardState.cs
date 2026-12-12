using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the state of all keys.</summary>
[Dll("user32.dll")]
public static class SetKeyboardState
{
    public static bool Call(uint p)
    {
        M.ReadBytes(p, 256).CopyTo(KeyStates, 0);
        return true;
    }
}
