using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Makes the next GetMessage return WM_QUIT (FALSE).</summary>
[Dll("user32.dll")]
public static class PostQuitMessage
{
    public static void Call(int code)
    {
        Ui.QuitPosted = true;
        Ui.QuitCode = (uint)code;
    }
}
