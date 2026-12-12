using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrCmpNIW
{
    public static int Call(uint a, uint b, int n) => Math.Sign(string.Compare(M.ReadUtf16(a, n), M.ReadUtf16(b, n), StringComparison.OrdinalIgnoreCase));
}
