using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Swaps the buffers of an OpenGL window.</summary>
[Dll("opengl32.dll")]
public static class wglSwapBuffers
{
    public static bool Call(uint hdc) => false;
}
