using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathRenameExtensionA
{
    public static bool Call(uint p, uint ext)
    {
        PathRemoveExtensionA.Call(p);
        E.WriteAnsiString(p, A(p) + A(ext));
        return true;
    }
}
