using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Returns the last OpenGL error.</summary>
[Dll("opengl32.dll")]
public static class glGetError
{
    public static uint Call() => 0;
}
