using Sharp86.Loader;

namespace Sharp86.Runtime;

/// <summary>A loaded module: either a real PE DLL/EXE or a built-in (.NET) DLL.</summary>
public sealed class Module
{
    /// <summary>File name, e.g. "KERNEL32.dll".</summary>
    public required string Name;

    /// <summary>Load address, which is also the module handle (HMODULE).</summary>
    public uint Base;

    /// <summary>The PE file; null = built-in (implemented in .NET).</summary>
    public PeImage? Image;

    /// <summary>Path of the file on the host; empty for built-in DLLs.</summary>
    public string HostPath = string.Empty;

    /// <summary>Addresses of the functions exported by name.</summary>
    public Dictionary<string, uint> Exports = new(StringComparer.Ordinal);

    /// <summary>Addresses of the functions exported by ordinal.</summary>
    public Dictionary<ushort, uint> OrdinalExports = new();

    /// <summary>Exports that are implemented in another DLL (export name -> "dll.name").</summary>
    public Dictionary<string, string> Forwarders = new(StringComparer.Ordinal);

    /// <summary>The entry point (DllMain) has been called.</summary>
    public bool Initialized;
}
