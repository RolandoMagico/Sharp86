using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathFindFileNameW
{
    public static uint Call(uint p)
    {
        string s = U(p);
        return p + (uint)(s.LastIndexOfAny(['\\', '/']) + 1) * 2;
    }
}
