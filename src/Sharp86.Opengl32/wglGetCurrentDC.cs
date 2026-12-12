using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Returns the DC of the current OpenGL context (none).</summary>
[Dll("opengl32.dll")]
public static class wglGetCurrentDC
{
    public static uint Call() => 0;
}
