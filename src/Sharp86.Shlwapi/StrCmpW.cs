using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrCmpW
{
    public static int Call(uint a, uint b) => Math.Sign(string.CompareOrdinal(U(a), U(b)));
}
