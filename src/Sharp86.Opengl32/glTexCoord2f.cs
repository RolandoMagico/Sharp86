using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glTexCoord2f (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glTexCoord2f
{
    public static void Call(float s, float t) { }
}
