using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glOrtho (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glOrtho
{
    public static void Call(double left, double right, double bottom, double top, double near, double far) { }
}
