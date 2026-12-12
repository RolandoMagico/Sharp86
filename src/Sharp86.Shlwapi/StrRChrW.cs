using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class StrRChrW
{
    public static uint Call(uint s, uint end, uint c)
    {
        int i = U(s).LastIndexOf((char)c);
        return i < 0 ? 0 : s + (uint)i * 2;
    }
}
