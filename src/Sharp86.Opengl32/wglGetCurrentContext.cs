using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Returns the current OpenGL context (none).</summary>
[Dll("opengl32.dll")]
public static class wglGetCurrentContext
{
    public static uint Call() => 0;
}
