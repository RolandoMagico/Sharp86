using Sharp86.Core;
using Sharp86.Cpu;

namespace Sharp86.Runtime;

/// <summary>Context of an API call: access to the emulator, memory and (variadic) arguments.</summary>
/// <param name="emu">The emulator.</param>
/// <param name="argBase">Guest address of the first argument.</param>
/// <param name="returnAddress">Guest address to which the call returns.</param>
/// <param name="name">Name under which the function was imported.</param>
public sealed class ApiCall(Emulator emu, uint argBase, uint returnAddress, string name)
{
    /// <summary>Gets the emulator.</summary>
    public Emulator Emu { get; } = emu;

    /// <summary>Gets the guest memory.</summary>
    public Memory Mem => this.Emu.Mem;

    /// <summary>Gets the emulated CPU.</summary>
    public X86Cpu Cpu => this.Emu.Cpu;

    /// <summary>Gets the guest address of the first argument on the stack.</summary>
    public uint ArgBase { get; } = argBase;

    /// <summary>Gets the guest address to which the call returns.</summary>
    public uint ReturnAddress { get; } = returnAddress;

    /// <summary>Gets the name under which the function was imported.</summary>
    public string Name { get; } = name;

    /// <summary>Gets or sets a value indicating whether the handler has set EIP/ESP itself (e.g. longjmp) – no normal return.</summary>
    public bool ControlTransferred { get; set; }

    /// <summary>Reads the 32-bit argument in the given stack slot (0 = first).</summary>
    /// <param name="slot">Number of the 32-bit slot on the stack.</param>
    /// <returns>The value of the argument.</returns>
    public uint Arg(int slot) => this.Mem.Read32(this.ArgBase + ((uint)slot * 4));

    /// <summary>Gives access to the variadic arguments starting at the given stack slot.</summary>
    /// <param name="fromSlot">Number of the first slot, i.e. the size of the fixed arguments divided by 4.</param>
    /// <returns>The arguments.</returns>
    public VaList Args(int fromSlot) => new(this.Mem, this.ArgBase + ((uint)fromSlot * 4));
}
