namespace Sharp86.Core;

/// <summary>Access to an unmapped address in the emulated 32-bit address space.</summary>
/// <param name="address">Guest address that was accessed.</param>
/// <param name="write">The access was a write.</param>
public sealed class MemoryFault(uint address, bool write)
    : Exception($"Memory access fault while {(write ? "writing" : "reading")} at address 0x{address:X8}")
{
    /// <summary>Gets the guest address that was accessed.</summary>
    public uint Address { get; } = address;

    /// <summary>Gets a value indicating whether the access was a write.</summary>
    public bool IsWrite { get; } = write;
}
