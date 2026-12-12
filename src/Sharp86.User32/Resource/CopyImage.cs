using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies an image (the same handle is returned).</summary>
[Dll("user32.dll")]
public static class CopyImage
{
    public static uint Call(uint image, uint type, int cx, int cy, uint flags) => image;
}
