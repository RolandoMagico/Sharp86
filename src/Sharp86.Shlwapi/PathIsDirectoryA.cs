using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathIsDirectoryA
{
    public static bool Call(uint p) => Directory.Exists(E.Paths.ToHost(A(p)));
}
