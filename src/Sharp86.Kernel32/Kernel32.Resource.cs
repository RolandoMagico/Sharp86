using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: resources.</content>
public static partial class Kernel32
{
    /// <summary>Passes a resource type or name to a callback as Windows does: an ID as MAKEINTRESOURCE, a string as a temporary copy.</summary>
    public static uint ResArg(ResId id, bool wide, List<uint> temps)
    {
        if (id.IsId)
        {
            return id.Id;
        }

        uint p = wide ? E.AllocUtf16(id.Name!) : E.ProcessHeap.Alloc((uint)id.Name!.Length + 1);
        if (!wide)
        {
            E.WriteAnsiString(p, id.Name!);
        }

        temps.Add(p);
        return p;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>EnumResourceLanguagesA, EnumResourceLanguagesW: calls a callback for every language of a resource.</summary>
    [ExportAnsiAndWide]
    public static bool EnumResourceLanguages(uint hModule, uint type, uint name, uint proc, uint lParam, bool wide)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812); // ERROR_RESOURCE_DATA_NOT_FOUND
        }

        var langs = PeResources.Languages(M, b, Res.Id(type, wide), Res.Id(name, wide));
        if (langs.Count == 0)
        {
            return FailB(1814);
        }

        foreach (var lang in langs)
        {
            if (E.CallGuest(proc, hModule, type, name, lang, lParam) == 0)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>EnumResourceNamesA, EnumResourceNamesW: calls a callback for every resource of a type.</summary>
    [ExportAnsiAndWide]
    public static bool EnumResourceNames(uint hModule, uint type, uint proc, uint lParam, bool wide)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812);
        }

        var names = PeResources.Names(M, b, Res.Id(type, wide));
        if (names.Count == 0)
        {
            return FailB(1813);
        }

        var temps = new List<uint>();
        try
        {
            foreach (var n in names)
            {
                if (E.CallGuest(proc, hModule, type, ResArg(n, wide, temps), lParam) == 0)
                {
                    break;
                }
            }
        }
        finally
        {
            foreach (var t in temps)
            {
                E.ProcessHeap.Free(t);
            }
        }

        return true;
    }

    /// <summary>EnumResourceTypesA, EnumResourceTypesW: calls a callback for every resource type of a module.</summary>
    [ExportAnsiAndWide]
    public static bool EnumResourceTypes(uint hModule, uint proc, uint lParam, bool wide)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812);
        }

        var temps = new List<uint>();
        try
        {
            foreach (var t in PeResources.Types(M, b))
            {
                if (E.CallGuest(proc, hModule, ResArg(t, wide, temps), lParam) == 0)
                {
                    break;
                }
            }
        }
        finally
        {
            foreach (var t in temps)
            {
                E.ProcessHeap.Free(t);
            }
        }

        return true;
    }

    /// <summary>FindResourceA, FindResourceW: finds a resource in a module (hModule 0 = the EXE). Returns the HRSRC or 0 (ERROR_RESOURCE_TYPE_NOT_FOUND).</summary>
    [ExportAnsiAndWide]
    public static uint FindResource(uint hModule, uint name, uint type, bool wide)
    {
        uint h = Res.Find(hModule, Res.Id(type, wide), Res.Id(name, wide));
        return h != 0 ? h : Fail(1813);
    }

    /// <summary>FindResourceExA, FindResourceExW: finds a resource of a given language (0 = any).</summary>
    [ExportAnsiAndWide]
    public static uint FindResourceEx(uint hModule, uint type, uint name, uint lang, bool wide)
    {
        uint h = Res.Find(hModule, Res.Id(type, wide), Res.Id(name, wide), (ushort)lang);
        if (h == 0 && lang != 0)
        {
            h = Res.Find(hModule, Res.Id(type, wide), Res.Id(name, wide));
        }

        return h != 0 ? h : Fail(1813);
    }

    /// <summary>Frees a resource (no-op; resources live as long as their module).</summary>
    [Export]
    public static bool FreeResource(uint hResData) => false;

    /// <summary>Returns the address of a resource's data (the resource is already mapped with its module).</summary>
    [Export]
    public static uint LoadResource(uint hModule, uint hResInfo)
    {
        uint b = Res.ModuleBase(hModule);
        return hResInfo == 0 || b == 0 ? Fail(ERROR_INVALID_HANDLE) : PeResources.Data(M, b, hResInfo).Data;
    }

    /// <summary>Returns a pointer to resource data (identical to the HGLOBAL from LoadResource).</summary>
    [Export]
    public static uint LockResource(uint hResData) => hResData;

    /// <summary>Returns the size of a resource in bytes.</summary>
    [Export]
    public static uint SizeofResource(uint hModule, uint hResInfo)
    {
        uint b = Res.ModuleBase(hModule);
        return hResInfo == 0 || b == 0 ? Fail(ERROR_INVALID_HANDLE) : PeResources.Data(M, b, hResInfo).Size;
    }
}
