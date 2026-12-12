using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Calls a callback for every resource of a type.</summary>
[Dll("kernel32.dll")]
public static class EnumResourceNamesA
{
    public static bool Call(uint hModule, uint type, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0) return FailB(1812);
        var names = PeResources.Names(M, b, Res.Id(type, false));
        if (names.Count == 0) return FailB(1813);
        var temps = new List<uint>();
        try
        {
            foreach (var n in names)
                if (E.CallGuest(proc, hModule, type, ResArg(n, false, temps), lParam) == 0) break;
        }
        finally { foreach (var t in temps) E.ProcessHeap.Free(t); }
        return true;
    }
}
