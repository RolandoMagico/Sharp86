using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: virtual memory and memory access checks.</content>
public static partial class Kernel32
{
    [Export]
    public static bool FlushInstructionCache(uint h, uint a, uint s) => true;

    [Export]
    public static uint GetSystemFileCacheSize(uint a, uint b, uint c) => 0;

    [Export]
    public static bool IsBadCodePtr(uint p) => !M.IsMapped(p) && p < ApiRegistry.ThunkBase;

    [Export]
    public static bool IsBadReadPtr(uint p, uint n) => (p == 0 && n > 0) || !M.IsRangeMapped(p, n);

    /// <summary>IsBadStringPtrA, IsBadStringPtrW: checks whether a string cannot be read.</summary>
    [ExportAnsiAndWide]
    public static bool IsBadStringPtr(uint p, uint max) => p == 0 || !M.IsMapped(p);

    [Export]
    public static bool IsBadWritePtr(uint p, uint n) => IsBadReadPtr(p, n);

    [Export]
    public static bool ReadProcessMemory(uint h, uint src, uint dst, uint n, uint pRead)
    {
        M.Copy(dst, src, n);
        M.WriteOptional32(pRead, n);

        return true;
    }

    [Export]
    public static void RtlFillMemory(uint dst, uint n, uint fill) => M.Fill(dst, (byte)fill, n);

    [Export]
    public static void RtlMoveMemory(uint dst, uint src, uint n) => M.Copy(dst, src, n);

    // Rtl*Memory are exported by kernel32 as well
    [Export]
    public static void RtlZeroMemory(uint dst, uint n) => M.Fill(dst, 0, n);

    [Export]
    public static uint VirtualAlloc(uint addr, uint size, uint type, uint protect)
    {
        const uint MEM_COMMIT = 0x1000;
        if (size == 0)
        {
            return Fail(ERROR_INVALID_PARAMETER);
        }

        if (addr != 0)
        {
            var region = E.Space.Find(addr);
            if (region != null)
            {
                if ((type & MEM_COMMIT) == 0)
                {
                    return Fail(ERROR_INVALID_PARAMETER);
                }

                E.Space.Commit(addr, size);
                return addr & ~(Memory.PageSize - 1);
            }

            uint b = E.Space.Allocate(addr & ~(AddressSpace.Granularity - 1), size + (addr & (AddressSpace.Granularity - 1)), false, protect);
            if (b == 0)
            {
                return Fail(487); // ERROR_INVALID_ADDRESS
            }

            if ((type & MEM_COMMIT) != 0)
            {
                E.Space.Commit(addr, size);
            }

            return addr & ~(Memory.PageSize - 1);
        }

        uint p = E.Space.Allocate(0, size, (type & MEM_COMMIT) != 0, protect);
        return p != 0 ? p : Fail(ERROR_NOT_ENOUGH_MEMORY);
    }

    [Export]
    public static uint VirtualAllocEx(uint hProc, uint addr, uint size, uint type, uint protect) => VirtualAlloc(addr, size, type, protect);

    [Export]
    public static bool VirtualFree(uint addr, uint size, uint type)
    {
        if (E.Space.Find(addr) is { Type: not AddressSpace.MEM_PRIVATE })
        {
            return FailB(ERROR_INVALID_PARAMETER); // e.g. a mapped file: Age of Empires tries this and relies on the error
        }

        if ((type & 0x8000) != 0)
        {
            return E.Space.Release(addr) || FailB(487); // MEM_RELEASE
        }

        if ((type & 0x4000) != 0)
        {
            E.Space.Decommit(addr, size);
            return true;
        } // MEM_DECOMMIT

        return FailB(ERROR_INVALID_PARAMETER);
    }

    [Export]
    public static bool VirtualLock(uint a, uint s) => true;

    [Export]
    public static bool VirtualProtect(uint addr, uint size, uint prot, uint pOld)
    {
        var r = E.Space.Find(addr);
        M.WriteOptional32(pOld, r?.Protect ?? 0x40);

        if (r != null)
        {
            r.Protect = prot;
        }

        return true;
    }

    [Export]
    public static bool VirtualProtectEx(uint h, uint addr, uint size, uint prot, uint pOld) => VirtualProtect(addr, size, prot, pOld);

    [Export]
    public static uint VirtualQuery(uint addr, uint mbi, uint len)
    {
        if (len < 28)
        {
            return Fail(ERROR_INSUFFICIENT_BUFFER);
        }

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
        {
            end += Memory.PageSize;
        }

        M.Write32(mbi + 4, r.Base);
        M.Write32(mbi + 8, r.AllocProtect);
        M.Write32(mbi + 12, end - page);
        M.Write32(mbi + 16, committed ? AddressSpace.MEM_COMMIT : AddressSpace.MEM_RESERVE);
        M.Write32(mbi + 20, committed ? r.Protect : 0);
        M.Write32(mbi + 24, r.Type);
        return 28;
    }

    [Export]
    public static uint VirtualQueryEx(uint h, uint addr, uint mbi, uint len) => VirtualQuery(addr, mbi, len);

    [Export]
    public static bool VirtualUnlock(uint a, uint s) => true;

    [Export]
    public static bool WriteProcessMemory(uint h, uint dst, uint src, uint n, uint pWritten)
    {
        M.Copy(dst, src, n);
        M.WriteOptional32(pWritten, n);

        return true;
    }
}
