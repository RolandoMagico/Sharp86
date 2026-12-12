using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glEnableClientState (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glEnableClientState
{
    public static void Call(uint array) { }
}
