using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Makes an OpenGL context current (only "none" works).</summary>
[Dll("opengl32.dll")]
public static class wglMakeCurrent
{
    public static bool Call(uint hdc, uint hglrc) => hglrc == 0;
}
