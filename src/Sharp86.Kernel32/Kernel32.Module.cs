using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: DLLs and modules.</content>
public static partial class Kernel32
{
    public static uint ModuleHandle(string? name)
    {
        if (name == null)
        {
            return E.MainModule.Base;
        }

        string file = Path.GetFileName(name.Replace('\\', '/'));
        if (!Path.HasExtension(file))
        {
            file += ".dll";
        }

        var m = E.Modules.FirstOrDefault(x => string.Equals(x.Name, file, StringComparison.OrdinalIgnoreCase));
        if (m != null)
        {
            return m.Base;
        }

        if (string.Equals(file, E.MainModule.Name, StringComparison.OrdinalIgnoreCase))
        {
            return E.MainModule.Base;
        }

        // System libraries are always loaded on Windows
        string n = ApiRegistry.NormalizeDll(file);
        if (n is "kernel32.dll" or "ntdll.dll" or "kernelbase.dll")
        {
            return E.LoadModule(file)?.Base ?? 0;
        }

        return Fail(ERROR_MOD_NOT_FOUND);
    }

    public static bool ModuleHandleEx(uint flags, uint name, uint ph, bool wide)
    {
        uint h;
        if ((flags & 4) != 0)
        {
            // GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS
            var m = E.Modules.FirstOrDefault(x => x.Image != null && name >= x.Base && name < x.Base + x.Image.SizeOfImage);
            h = m?.Base ?? (name >= ApiRegistry.ThunkBase ? E.Modules.FirstOrDefault(x => x.Image == null)?.Base ?? 0 : 0);
        }
        else
        {
            h = ModuleHandle(name == 0 ? null : Utf16OrAnsi(name, wide));
        }

        if (ph != 0)
        {
            M.Write32(ph, h);
        }

        return h != 0 || FailB(ERROR_MOD_NOT_FOUND);
    }

    public static string ModulePath(uint hModule)
    {
        var m = E.ModuleByHandle(hModule);
        if (m == null)
        {
            return string.Empty;
        }

        if (m == E.MainModule)
        {
            return E.ExeWinPath;
        }

        return m.Image != null ? E.Paths.ToWin(m.HostPath) : @"C:\windows\system32\" + m.Name.ToLowerInvariant();
    }

    public static uint LoadLib(string name)
    {
        var m = E.LoadModule(name);
        if (m == null)
        {
            if (E.Options.Trace)
            {
                E.Log($"[load] LoadLibrary(\"{name}\") – not found");
            }

            return Fail(ERROR_MOD_NOT_FOUND);
        }

        E.InitializeModules();
        return m.Base;
    }

    public static bool NameOut(string s, uint buf, uint pSize, bool wide, bool countIncludesNul = false)
    {
        uint size = M.Read32(pSize);
        if (size < s.Length + 1)
        {
            M.Write32(pSize, (uint)s.Length + 1);
            return FailB(ERROR_INSUFFICIENT_BUFFER);
        }

        if (wide)
        {
            M.WriteUtf16(buf, s);
        }
        else
        {
            E.WriteAnsiString(buf, s);
        }

        M.Write32(pSize, (uint)s.Length + (countIncludesNul ? 1u : 0u));
        return true;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool DisableThreadLibraryCalls(uint h) => true;

    [Export]
    public static bool FreeLibrary(uint h) => true;

    [Export]
    public static void FreeLibraryAndExitThread(uint h, uint code) => ExitThread(code);

    /// <summary>GetModuleFileNameA, GetModuleFileNameW: returns the path of a module.</summary>
    [ExportAnsiAndWide]
    public static uint GetModuleFileName(uint hModule, uint buf, uint size, bool wide)
    {
        if (E.ModuleByHandle(hModule) == null)
        {
            return Fail(ERROR_MOD_NOT_FOUND);
        }

        return OutTrunc(ModulePath(hModule), buf, size, wide);
    }

    /// <summary>GetModuleFileNameExA, GetModuleFileNameExW: returns the path of a module (psapi).</summary>
    [ExportAnsiAndWide]
    public static uint GetModuleFileNameEx(uint proc, uint mod, uint buf, uint size, bool wide) => GetModuleFileName(mod, buf, size, wide);

    /// <summary>GetModuleHandleA, GetModuleHandleW: returns the handle of a loaded module.</summary>
    [ExportAnsiAndWide]
    public static uint GetModuleHandle(uint name, bool wide) => ModuleHandle(name == 0 ? null : Utf16OrAnsi(name, wide));

    /// <summary>GetModuleHandleExA, GetModuleHandleExW: returns the handle of a loaded module.</summary>
    [ExportAnsiAndWide]
    public static bool GetModuleHandleEx(uint flags, uint name, uint ph, bool wide) => ModuleHandleEx(flags, name, ph, wide);

    [Export]
    public static uint GetProcAddress(uint hModule, uint name)
    {
        var m = E.ModuleByHandle(hModule);
        if (m == null)
        {
            return Fail(ERROR_INVALID_HANDLE);
        }

        uint addr;
        string what;
        if (name < 0x10000)
        {
            what = "#" + name;
            addr = E.GetExportByOrdinal(m, (ushort)name);
        }
        else
        {
            what = A(name);
            addr = E.GetExport(m, what);
        }

        if (addr == 0)
        {
            if (E.Options.Trace)
            {
                E.Log($"[api] GetProcAddress({m.Name}, {what}) -> not implemented, returning NULL");
            }

            return Fail(ERROR_PROC_NOT_FOUND);
        }

        return addr;
    }

    /// <summary>K32GetModuleFileNameExA, K32GetModuleFileNameExW: returns the path of a module (psapi).</summary>
    [ExportAnsiAndWide]
    public static uint K32GetModuleFileNameEx(uint proc, uint mod, uint buf, uint size, bool wide) => GetModuleFileName(mod, buf, size, wide);

    /// <summary>LoadLibraryA, LoadLibraryW: loads a DLL.</summary>
    [ExportAnsiAndWide]
    public static uint LoadLibrary(uint name, bool wide) => LoadLib(Utf16OrAnsi(name, wide));

    /// <summary>LoadLibraryExA, LoadLibraryExW: loads a DLL.</summary>
    [ExportAnsiAndWide]
    public static uint LoadLibraryEx(uint name, uint hFile, uint flags, bool wide) => LoadLib(Utf16OrAnsi(name, wide));
}
