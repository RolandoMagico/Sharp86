using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glTexSubImage1D (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glTexSubImage1D
{
    public static void Call(uint target, int level, int xoffset, int width, uint format, uint type, uint pixels) { }
}
