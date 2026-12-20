using System.Reflection;

namespace Sharp86.Runtime;

/// <summary>An imported API function or variable together with its thunk.</summary>
public sealed class ApiEntry
{
    /// <summary>Name of the DLL as requested by the program.</summary>
    public required string Dll;

    /// <summary>Export name, or "#" and the ordinal.</summary>
    public required string Name;

    /// <summary>The .NET implementation; null = not implemented.</summary>
    public MethodInfo? Method;

    /// <summary>The caller removes the arguments (cdecl) instead of the function (stdcall).</summary>
    public bool Cdecl;

    /// <summary>The W version of a function with <see cref="ExportAnsiAndWideAttribute"/> is called.</summary>
    public bool Wide;

    /// <summary>Size of the arguments on the stack in bytes.</summary>
    public int ArgBytes;

    /// <summary>Types of the parameters, used to read the arguments from the stack.</summary>
    public ParamKind[] Params = [];

    /// <summary>Guest address: the thunk of a function or the address of a variable.</summary>
    public uint Address;

    /// <summary>The export is a variable, not a function.</summary>
    public bool IsData;

    /// <summary>Gets the name as "dll!name".</summary>
    public string FullName => $"{this.Dll}!{this.Name}";
}
