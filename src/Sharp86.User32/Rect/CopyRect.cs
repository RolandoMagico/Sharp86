using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies a rectangle.</summary>
[Dll("user32.dll")]
public static class CopyRect
{
    public static bool Call(uint dst, uint src)
    {
        if (dst == 0 || src == 0) return false;
        G.WriteRect(dst, G.ReadRect(src));
        return true;
    }
}
