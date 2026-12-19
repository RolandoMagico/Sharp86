namespace Sharp86.Loader;

/// <summary>One imported function of a PE file.</summary>
public sealed class PeImport
{
    /// <summary>Name of the DLL as written in the import table.</summary>
    public required string Dll;

    /// <summary>Name of the function; null = import by <see cref="Ordinal"/>.</summary>
    public string? Name;

    /// <summary>Ordinal of the function, if it is imported by number.</summary>
    public ushort Ordinal;

    /// <summary>Absolute address of the IAT entry that receives the function's address.</summary>
    public uint IatAddress;

    /// <summary>True for delay-load imports: resolved at the first call by the program's own helper (LoadLibrary + GetProcAddress).</summary>
    public bool Delay;

    /// <summary>Formats the import as "dll!name" or "dll!#ordinal".</summary>
    /// <returns>The text.</returns>
    public override string ToString() => this.Name != null ? $"{this.Dll}!{this.Name}" : $"{this.Dll}!#{this.Ordinal}";
}
