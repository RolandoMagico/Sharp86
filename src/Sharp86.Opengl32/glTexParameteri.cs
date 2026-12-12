using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>OpenGL glTexParameteri (no-op: there is never a current context).</summary>
[Dll("opengl32.dll")]
public static class glTexParameteri
{
    public static void Call(uint target, uint name, int value) { }
}
