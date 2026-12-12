using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathAppendA
{
    public static bool Call(uint p, uint more)
    {
        E.WriteAnsiString(p, Normalize(Combine(A(p), A(more))));
        return true;
    }
}
