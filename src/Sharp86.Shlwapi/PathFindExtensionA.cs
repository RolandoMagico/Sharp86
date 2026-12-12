using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathFindExtensionA
{
    public static uint Call(uint p)
    {
        string s = A(p);
        int d = s.LastIndexOf('.');
        return p + (uint)(d > s.LastIndexOf('\\') ? d : s.Length);
    }
}
