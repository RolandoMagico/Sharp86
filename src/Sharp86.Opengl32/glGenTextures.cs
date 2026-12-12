using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Opengl32;

/// <summary>Generates texture names.</summary>
[Dll("opengl32.dll")]
public static class glGenTextures
{
    public static void Call(int n, uint textures)
    {
        for (int i = 0; i < n; i++) M.Write32(textures + (uint)i * 4, (uint)(i + 1));;
    }
}
