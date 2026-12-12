using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class VirtualQuery
{
    public static uint Call(uint addr, uint mbi, uint len)
    {
        if (len < 28)
            return Fail(ERROR_INSUFFICIENT_BUFFER);
        uint page = addr & ~(Memory.PageSize - 1);
        var r = E.Space.Find(addr);
        M.Fill(mbi, 0, 28);
        M.Write32(mbi, page);
        if (r == null)
        {
            // free range up to the next region
            uint next = E.Space.Regions.Where(x => x.Base > addr).Select(x => x.Base).DefaultIfEmpty(0x7FFF0000u).Min();
            M.Write32(mbi + 12, next - page);
            M.Write32(mbi + 16, AddressSpace.MEM_FREE);
            M.Write32(mbi + 20, 1); // PAGE_NOACCESS
            return 28;
        }

        bool committed = M.IsMapped(page);
        uint end = page;
        while (end < r.End && M.IsMapped(end) == committed)
            end += Memory.PageSize;
        M.Write32(mbi + 4, r.Base);
        M.Write32(mbi + 8, r.AllocProtect);
        M.Write32(mbi + 12, end - page);
        M.Write32(mbi + 16, committed ? AddressSpace.MEM_COMMIT : AddressSpace.MEM_RESERVE);
        M.Write32(mbi + 20, committed ? r.Protect : 0);
        M.Write32(mbi + 24, r.Type);
        return 28;
    }
}
