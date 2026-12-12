using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRemoveFileSpecA
{
    public static bool Call(uint p)
    {
        string s = A(p);
        E.WriteAnsiString(p, RemoveFileSpec(s));
        return s.Contains('\\');
    }
}
