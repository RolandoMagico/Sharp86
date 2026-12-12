using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class VirtualAlloc
{
    public static uint Call(uint addr, uint size, uint type, uint protect)
    {
        const uint MEM_COMMIT = 0x1000;
        if (size == 0)
            return Fail(ERROR_INVALID_PARAMETER);
        if (addr != 0)
        {
            var region = E.Space.Find(addr);
            if (region != null)
            {
                if ((type & MEM_COMMIT) == 0)
                    return Fail(ERROR_INVALID_PARAMETER);
                E.Space.Commit(addr, size);
                return addr & ~(Memory.PageSize - 1);
            }

            uint b = E.Space.Allocate(addr & ~(AddressSpace.Granularity - 1), size + (addr & (AddressSpace.Granularity - 1)), false, protect);
            if (b == 0)
                return Fail(487); // ERROR_INVALID_ADDRESS
            if ((type & MEM_COMMIT) != 0)
                E.Space.Commit(addr, size);
            return addr & ~(Memory.PageSize - 1);
        }

        uint p = E.Space.Allocate(0, size, (type & MEM_COMMIT) != 0, protect);
        return p != 0 ? p : Fail(ERROR_NOT_ENOUGH_MEMORY);
    }
}
