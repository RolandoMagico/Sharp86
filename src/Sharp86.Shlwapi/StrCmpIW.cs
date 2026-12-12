using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrCmpIW
{
    public static int Call(uint a, uint b) => Math.Sign(string.Compare(U(a), U(b), StringComparison.OrdinalIgnoreCase));
}
