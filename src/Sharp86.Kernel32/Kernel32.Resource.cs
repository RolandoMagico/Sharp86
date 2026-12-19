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

    /// <summary>Calls a callback for every language of a resource.</summary>
    [Export]
    public static bool EnumResourceLanguagesA(uint hModule, uint type, uint name, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812); // ERROR_RESOURCE_DATA_NOT_FOUND
        }

        var langs = PeResources.Languages(M, b, Res.Id(type, false), Res.Id(name, false));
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

    /// <summary>Calls a callback for every language of a resource.</summary>
    [Export]
    public static bool EnumResourceLanguagesW(uint hModule, uint type, uint name, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812); // ERROR_RESOURCE_DATA_NOT_FOUND
        }

        var langs = PeResources.Languages(M, b, Res.Id(type, true), Res.Id(name, true));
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

    /// <summary>Calls a callback for every resource of a type.</summary>
    [Export]
    public static bool EnumResourceNamesA(uint hModule, uint type, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812);
        }

        var names = PeResources.Names(M, b, Res.Id(type, false));
        if (names.Count == 0)
        {
            return FailB(1813);
        }

        var temps = new List<uint>();
        try
        {
            foreach (var n in names)
            {
                if (E.CallGuest(proc, hModule, type, ResArg(n, false, temps), lParam) == 0)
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

    /// <summary>Calls a callback for every resource of a type.</summary>
    [Export]
    public static bool EnumResourceNamesW(uint hModule, uint type, uint proc, uint lParam)
    {
        uint b = Res.ModuleBase(hModule);
        if (b == 0)
        {
            return FailB(1812);
        }

        var names = PeResources.Names(M, b, Res.Id(type, true));
        if (names.Count == 0)
        {
            return FailB(1813);
        }

        var temps = new List<uint>();
        try
        {
            foreach (var n in names)
            {
                if (E.CallGuest(proc, hModule, type, ResArg(n, true, temps), lParam) == 0)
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

    /// <summary>Calls a callback for every resource type of a module.</summary>
    [Export]
    public static bool EnumResourceTypesA(uint hModule, uint proc, uint lParam)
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
                if (E.CallGuest(proc, hModule, ResArg(t, false, temps), lParam) == 0)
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

    /// <summary>Calls a callback for every resource type of a module.</summary>
    [Export]
    public static bool EnumResourceTypesW(uint hModule, uint proc, uint lParam)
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
                if (E.CallGuest(proc, hModule, ResArg(t, true, temps), lParam) == 0)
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

    /// <summary>Finds a resource in a module (hModule 0 = the EXE). Returns the HRSRC or 0 (ERROR_RESOURCE_TYPE_NOT_FOUND).</summary>
    [Export]
    public static uint FindResourceA(uint hModule, uint name, uint type)
    {
        uint h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false));
        return h != 0 ? h : Fail(1813);
    }

    /// <summary>Finds a resource of a given language (0 = any).</summary>
    [Export]
    public static uint FindResourceExA(uint hModule, uint type, uint name, uint lang)
    {
        uint h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false), (ushort)lang);
        if (h == 0 && lang != 0)
        {
            h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false));
        }

        return h != 0 ? h : Fail(1813);
    }

    /// <summary>Finds a resource of a given language (0 = any).</summary>
    [Export]
    public static uint FindResourceExW(uint hModule, uint type, uint name, uint lang)
    {
        uint h = Res.Find(hModule, Res.Id(type, true), Res.Id(name, true), (ushort)lang);
        if (h == 0 && lang != 0)
        {
            h = Res.Find(hModule, Res.Id(type, true), Res.Id(name, true));
        }

        return h != 0 ? h : Fail(1813);
    }

    /// <summary>Finds a resource in a module (hModule 0 = the EXE). Returns the HRSRC or 0 (ERROR_RESOURCE_TYPE_NOT_FOUND).</summary>
    [Export]
    public static uint FindResourceW(uint hModule, uint name, uint type)
    {
        uint h = Res.Find(hModule, Res.Id(type, true), Res.Id(name, true));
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
        return hResInfo == 0 || b == 0 ? Fail(ERROR_INVALID_HANDLE) : PeResources.Data(M, b, hResInfo).data;
    }

    /// <summary>Returns a pointer to resource data (identical to the HGLOBAL from LoadResource).</summary>
    [Export]
    public static uint LockResource(uint hResData) => hResData;

    /// <summary>Returns the size of a resource in bytes.</summary>
    [Export]
    public static uint SizeofResource(uint hModule, uint hResInfo)
    {
        uint b = Res.ModuleBase(hModule);
        return hResInfo == 0 || b == 0 ? Fail(ERROR_INVALID_HANDLE) : PeResources.Data(M, b, hResInfo).size;
    }
}
