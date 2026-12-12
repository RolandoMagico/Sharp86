using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathIsRelativeW
{
    public static bool Call(uint p)
    {
        string s = U(p);
        return !(s.Length > 1 && s[1] == ':') && !s.StartsWith('\\');
    }
}
