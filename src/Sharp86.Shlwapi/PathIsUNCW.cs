using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

/// <summary>Checks whether a path is a UNC path ("\\\\server\\share").</summary>
[Dll("shlwapi.dll")]
public static class PathIsUNCW
{
    public static bool Call(uint path) => U(path).StartsWith(@"\\\\") && !U(path).StartsWith(@"\\\\?\\");
}
