using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glClearColor (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glClearColor
{
    public static void Call(float r, float g, float b, float a) { }
}
