using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathFileExistsW
{
    public static bool Call(uint p)
    {
        string h = E.Paths.ToHost(U(p));
        return File.Exists(h) || Directory.Exists(h);
    }
}
