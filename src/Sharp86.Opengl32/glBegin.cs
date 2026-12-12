using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glBegin (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glBegin
{
    public static void Call(uint mode) { }
}
