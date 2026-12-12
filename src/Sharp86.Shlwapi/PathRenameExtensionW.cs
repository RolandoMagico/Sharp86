using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRenameExtensionW
{
    public static bool Call(uint p, uint ext)
    {
        PathRemoveExtensionW.Call(p);
        M.WriteUtf16(p, U(p) + U(ext));
        return true;
    }
}
