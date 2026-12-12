using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Returns an OpenGL extension function (none).</summary>
[Dll("opengl32.dll")]
public static class wglGetProcAddress
{
    public static uint Call(uint name) => 0;
}
