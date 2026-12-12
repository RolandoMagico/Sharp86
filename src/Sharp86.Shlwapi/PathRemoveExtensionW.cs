using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRemoveExtensionW
{
    public static void Call(uint p)
    {
        string s = U(p);
        int d = s.LastIndexOf('.');
        if (d > s.LastIndexOf('\\'))
            M.WriteUtf16(p, s[..d]);
    }
}
