using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathStripPathW
{
    public static void Call(uint p) => M.WriteUtf16(p, Path.GetFileName(U(p).Replace('\\', '/')));
}
