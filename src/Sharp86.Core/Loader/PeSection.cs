namespace Sharp86.Loader;

/// <summary>One entry of the section table of a PE file.</summary>
public sealed class PeSection
{
    /// <summary>Name of the section, e.g. ".text".</summary>
    public required string Name;

    /// <summary>Address of the section relative to the image base.</summary>
    public uint VirtualAddress;

    /// <summary>Size of the section in memory.</summary>
    public uint VirtualSize;

    /// <summary>Position of the section's data in the file.</summary>
    public uint RawOffset;

    /// <summary>Size of the section's data in the file.</summary>
    public uint RawSize;

    /// <summary>Section flags (IMAGE_SCN_*).</summary>
    public uint Characteristics;
}
