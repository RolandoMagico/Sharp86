using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathStripPathA
{
    public static void Call(uint p) => E.WriteAnsiString(p, Path.GetFileName(A(p).Replace('\\', '/')));
}
