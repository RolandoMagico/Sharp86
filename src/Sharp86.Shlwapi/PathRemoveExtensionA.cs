using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRemoveExtensionA
{
    public static void Call(uint p)
    {
        string s = A(p);
        int d = s.LastIndexOf('.');
        if (d > s.LastIndexOf('\\'))
            E.WriteAnsiString(p, s[..d]);
    }
}
