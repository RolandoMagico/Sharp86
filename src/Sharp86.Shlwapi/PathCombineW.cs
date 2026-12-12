using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathCombineW
{
    public static uint Call(uint dst, uint a, uint b)
    {
        M.WriteUtf16(dst, Normalize(Combine(U(a), U(b))));
        return dst;
    }
}
