using Sharp86.Core;

namespace Sharp86.Runtime;

/// <summary>va_list on x86: simply a pointer into the stack.</summary>
/// <param name="mem">The guest memory.</param>
/// <param name="ptr">Guest address of the first argument.</param>
public sealed class VaList(Memory mem, uint ptr)
{
    /// <summary>Gets the guest address of the next argument.</summary>
    public uint Ptr { get; private set; } = ptr;

    /// <summary>Reads the next 32-bit argument.</summary>
    /// <returns>The value.</returns>
    public uint U32()
    {
        uint v = mem.Read32(this.Ptr);
        this.Ptr += 4;
        return v;
    }

    /// <summary>Reads the next 64-bit argument.</summary>
    /// <returns>The value.</returns>
    public ulong U64()
    {
        ulong v = mem.Read64(this.Ptr);
        this.Ptr += 8;
        return v;
    }

    /// <summary>Reads the next double argument.</summary>
    /// <returns>The value.</returns>
    public double F64() => BitConverter.UInt64BitsToDouble(this.U64());
}
