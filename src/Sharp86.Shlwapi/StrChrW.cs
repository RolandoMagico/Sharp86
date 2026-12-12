using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrChrW
{
    public static uint Call(uint s, uint c)
    {
        int i = U(s).IndexOf((char)c);
        return i < 0 ? 0 : s + (uint)i * 2;
    }
}
