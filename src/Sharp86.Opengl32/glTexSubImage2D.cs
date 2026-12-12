using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glTexSubImage2D (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glTexSubImage2D
{
    public static void Call(uint target, int level, int xoffset, int yoffset, int width, int height, uint format, uint type, uint pixels) { }
}
