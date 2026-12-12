using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Creates an OpenGL context (not implemented yet: NULL).</summary>
[Dll("opengl32.dll")]
public static class wglCreateContext
{
    public static uint Call(uint hdc)
    {
        E.Log("sharp86: wglCreateContext: OpenGL is not implemented yet – no context is created.");
        return Fail(2000); // ERROR_INVALID_PIXEL_FORMAT
    }
}
