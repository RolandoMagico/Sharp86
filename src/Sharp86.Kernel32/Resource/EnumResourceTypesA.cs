using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Calls a callback for every resource type of a module.</summary>
[Dll("kernel32.dll")]
public static class EnumResourceTypesA
{
    public static bool Call(uint hModule, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0) return FailB(1812);
        var temps = new List<uint>();
        try
        {
            foreach (var t in PeResources.Types(M, b))
                if (E.CallGuest(proc, hModule, ResArg(t, false, temps), lParam) == 0) break;
        }
        finally { foreach (var t in temps) E.ProcessHeap.Free(t); }
        return true;
    }
}
