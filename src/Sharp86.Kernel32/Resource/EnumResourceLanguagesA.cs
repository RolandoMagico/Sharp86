using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Calls a callback for every language of a resource.</summary>
[Dll("kernel32.dll")]
public static class EnumResourceLanguagesA
{
    public static bool Call(uint hModule, uint type, uint name, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0) return FailB(1812); // ERROR_RESOURCE_DATA_NOT_FOUND
        var langs = PeResources.Languages(M, b, Res.Id(type, false), Res.Id(name, false));
        if (langs.Count == 0) return FailB(1814);
        foreach (var lang in langs)
            if (E.CallGuest(proc, hModule, type, name, lang, lParam) == 0) break;
        return true;
    }
}
