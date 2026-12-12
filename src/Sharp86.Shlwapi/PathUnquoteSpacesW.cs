using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathUnquoteSpacesW
{
    public static void Call(uint p)
    {
        string s = U(p);
        if (s.Length > 1 && s[0] == '"' && s[^1] == '"')
            M.WriteUtf16(p, s[1..^1]);
    }
}
