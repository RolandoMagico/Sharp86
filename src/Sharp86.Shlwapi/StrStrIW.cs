using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrStrIW
{
    public static uint Call(uint h, uint n)
    {
        int i = U(h).IndexOf(U(n), StringComparison.OrdinalIgnoreCase);
        return i < 0 ? 0 : h + (uint)i * 2;
    }
}
