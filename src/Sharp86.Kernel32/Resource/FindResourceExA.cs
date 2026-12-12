using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Finds a resource of a given language (0 = any).</summary>
[Dll("kernel32.dll")]
public static class FindResourceExA
{
    public static uint Call(uint hModule, uint type, uint name, uint lang)
    {
        uint h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false), (ushort)lang);
        if (h == 0 && lang != 0) h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false));
        return h != 0 ? h : Fail(1813);
    }
}
