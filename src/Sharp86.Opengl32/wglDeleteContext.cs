using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Deletes an OpenGL context.</summary>
[Dll("opengl32.dll")]
public static class wglDeleteContext
{
    public static bool Call(uint hglrc) => false;
}
