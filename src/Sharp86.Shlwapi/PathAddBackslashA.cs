using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathAddBackslashA
{
    public static uint Call(uint p)
    {
        string s = A(p);
        if (!s.EndsWith('\\'))
            s += "\\";
        E.WriteAnsiString(p, s);
        return p + (uint)s.Length;
    }
}
