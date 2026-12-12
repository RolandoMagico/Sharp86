using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrStrA
{
    public static uint Call(uint h, uint n)
    {
        int i = A(h).IndexOf(A(n), StringComparison.Ordinal);
        return i < 0 ? 0 : h + (uint)i;
    }
}
