using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Returns an OpenGL string (NULL without a context).</summary>
[Dll("opengl32.dll")]
public static class glGetString
{
    public static uint Call(uint name) => 0;
}
