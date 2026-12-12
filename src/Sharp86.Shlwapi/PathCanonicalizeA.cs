using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathCanonicalizeA
{
    public static bool Call(uint dst, uint src)
    {
        E.WriteAnsiString(dst, Normalize(A(src)));
        return true;
    }
}
