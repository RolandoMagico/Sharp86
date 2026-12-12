using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathCombineA
{
    public static uint Call(uint dst, uint a, uint b)
    {
        E.WriteAnsiString(dst, Normalize(Combine(A(a), A(b))));
        return dst;
    }
}
