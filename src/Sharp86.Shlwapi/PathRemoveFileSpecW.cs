using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRemoveFileSpecW
{
    public static bool Call(uint p)
    {
        string s = U(p);
        M.WriteUtf16(p, RemoveFileSpec(s));
        return s.Contains('\\');
    }
}
