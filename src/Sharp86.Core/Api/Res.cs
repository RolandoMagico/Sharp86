using Sharp86.Loader;
using static Sharp86.Api.W;

namespace Sharp86.Api;

/// <summary>Resource access for API implementations (kernel32 FindResource, user32 LoadString/LoadIcon/LoadMenu, …).</summary>
public static class Res
{
    /// <summary>Base address of a module with a PE image (0 = the EXE); 0 for built-in modules without resources.</summary>
    /// <param name="hModule">Module handle; 0 = the EXE.</param>
    public static uint ModuleBase(uint hModule)
    {
        var m = E.ModuleByHandle(hModule);
        return m?.Image != null ? m.Base : 0;
    }

    /// <summary>Reads a resource type/name argument (MAKEINTRESOURCE or ANSI/UTF-16 string).</summary>
    /// <param name="p">Pointer to the name, or an integer ID below 0x10000.</param>
    /// <param name="wide">The name is UTF-16 instead of ANSI.</param>
    public static ResId Id(uint p, bool wide) => ResId.Read(M, p, wide, A);

    /// <summary>Finds a resource; returns the HRSRC (address of its data entry) or 0.</summary>
    /// <param name="hModule">Module handle; 0 = the EXE.</param>
    /// <param name="type">Resource type (RT_* or a name).</param>
    /// <param name="name">Name or ID of the resource.</param>
    /// <param name="lang">Language ID; 0 or a missing language = the first one available.</param>
    public static uint Find(uint hModule, ResId type, ResId name, ushort lang = 0)
    {
        uint b = ModuleBase(hModule);
        return b == 0 ? 0 : PeResources.Find(M, b, type, name, lang);
    }

    /// <summary>Finds a resource and returns its data (guest address and size); (0, 0) if missing.</summary>
    /// <param name="hModule">Module handle; 0 = the EXE.</param>
    /// <param name="type">Resource type (RT_* or a name).</param>
    /// <param name="name">Name or ID of the resource.</param>
    public static (uint data, uint size) Load(uint hModule, ResId type, ResId name)
    {
        uint b = ModuleBase(hModule);
        return b == 0 ? (0, 0) : PeResources.Data(M, b, PeResources.Find(M, b, type, name));
    }

    /// <summary>Like <see cref="Load"/>, searching the given module first and then the EXE.</summary>
    /// <param name="hModule">Module handle; 0 = the EXE.</param>
    /// <param name="type">Resource type (RT_* or a name).</param>
    /// <param name="name">Name or ID of the resource.</param>
    public static (uint data, uint size) LoadAny(uint hModule, ResId type, ResId name)
    {
        var r = Load(hModule, type, name);
        return r.data != 0 || hModule == 0 ? r : Load(0, type, name);
    }
}
