using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

[Dll("shlwapi.dll")]
public static class PathQuoteSpacesW
{
    public static void Call(uint p)
    {
        string s = U(p);
        if (s.Contains(' '))
            M.WriteUtf16(p, "\"" + s + "\"");
    }
}
