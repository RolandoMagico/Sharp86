using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the rectangle the cursor is confined to (the whole screen).</summary>
[Dll("user32.dll")]
public static class GetClipCursor
{
    public static bool Call(uint rect)
    {
        G.WriteRect(rect, new(0, 0, 1920, 1080));
        return true;
    }
}
