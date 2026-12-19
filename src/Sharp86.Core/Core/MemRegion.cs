namespace Sharp86.Core;

/// <summary>A range of the guest address space reserved with <see cref="AddressSpace.Allocate"/>.</summary>
public sealed class MemRegion
{
    /// <summary>First address of the range.</summary>
    public uint Base;

    /// <summary>Size in bytes.</summary>
    public uint Size;

    /// <summary>Current page protection (PAGE_* value).</summary>
    public uint Protect;

    /// <summary>Page protection given when the range was allocated (PAGE_* value).</summary>
    public uint AllocProtect;

    /// <summary>Kind of the memory: <see cref="AddressSpace.MEM_PRIVATE"/>, MEM_MAPPED or MEM_IMAGE.</summary>
    public uint Type;

    /// <summary>Description for diagnostics, e.g. the name of the module.</summary>
    public string Name = string.Empty;

    /// <summary>Gets the first address after the range.</summary>
    public uint End => this.Base + this.Size;
}
