using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glVertex2i (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glVertex2i
{
    public static void Call(int x, int y) { }
}
