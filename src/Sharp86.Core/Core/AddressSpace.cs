namespace Sharp86.Core;

/// <summary>Manages reserved ranges (VirtualAlloc semantics) on top of the flat memory.</summary>
/// <param name="mem">Memory in which the ranges are mapped.</param>
public sealed class AddressSpace(Memory mem)
{
    /// <summary>Allocation type or state: pages are committed (usable).</summary>
    public const uint MEM_COMMIT = 0x1000;

    /// <summary>Allocation type or state: the range is only reserved.</summary>
    public const uint MEM_RESERVE = 0x2000;

    /// <summary>State: the range is free.</summary>
    public const uint MEM_FREE = 0x10000;

    /// <summary>Memory type: private memory of the process.</summary>
    public const uint MEM_PRIVATE = 0x20000;

    /// <summary>Memory type: view of a file mapping.</summary>
    public const uint MEM_MAPPED = 0x40000;

    /// <summary>Memory type: loaded EXE or DLL.</summary>
    public const uint MEM_IMAGE = 0x1000000;

    /// <summary>Allocation granularity of Windows: new ranges start at multiples of 64 KB.</summary>
    public const uint Granularity = 0x10000;

    private readonly List<MemRegion> regions = [];

    /// <summary>Gets the memory in which the ranges are mapped.</summary>
    public Memory Mem { get; } = mem;

    /// <summary>Gets all reserved ranges, sorted by address.</summary>
    public IReadOnlyList<MemRegion> Regions => this.regions;

    /// <summary>Rounds up to a multiple of <paramref name="a"/>, which must be a power of two.</summary>
    /// <param name="v">Value to round up.</param>
    /// <param name="a">Alignment, a power of two.</param>
    /// <returns>The rounded value.</returns>
    public static uint AlignUp(uint v, uint a) => (uint)(((ulong)v + a - 1) & ~((ulong)a - 1));

    /// <summary>Finds the range that contains the address.</summary>
    /// <param name="addr">Guest address.</param>
    /// <returns>The range, or null if the address is free.</returns>
    public MemRegion? Find(uint addr)
    {
        foreach (var r in this.regions)
        {
            if (addr >= r.Base && (ulong)addr < (ulong)r.Base + r.Size)
            {
                return r;
            }
        }

        return null;
    }

    /// <summary>Checks whether a range lies in user space (64 KB up to 2 GB) and overlaps no reserved range.</summary>
    /// <param name="b">First address of the range.</param>
    /// <param name="size">Size in bytes.</param>
    /// <returns>True if the range is free.</returns>
    public bool IsFree(uint b, uint size)
    {
        ulong e = (ulong)b + size;
        if (e > 0x7FFF0000UL || b < 0x10000)
        {
            return false;
        }

        foreach (var r in this.regions)
        {
            if (b < (ulong)r.Base + r.Size && e > r.Base)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds a free range at or above <paramref name="hint"/>.</summary>
    /// <param name="size">Size in bytes.</param>
    /// <param name="hint">Address at which the search starts.</param>
    /// <returns>First address of the free range, or 0 if there is none.</returns>
    public uint FindFree(uint size, uint hint = 0x10000)
    {
        uint cand = AlignUp(Math.Max(hint, 0x10000), Granularity);
        size = AlignUp(size, Memory.PageSize);
        while ((ulong)cand + size <= 0x7FFF0000UL)
        {
            MemRegion? hit = null;
            foreach (var r in this.regions)
            {
                if (cand < (ulong)r.Base + r.Size && (ulong)cand + size > r.Base)
                {
                    hit = r;
                    break;
                }
            }

            if (hit == null)
            {
                return cand;
            }

            cand = AlignUp(hit.End, Granularity);
        }

        return 0;
    }

    /// <summary>Reserves (and optionally commits) a range; addr=0 searches for a free spot.</summary>
    /// <param name="addr">First address of the range; 0 = any free range.</param>
    /// <param name="size">Size in bytes; rounded up to whole pages.</param>
    /// <param name="commit">Make the pages usable at once.</param>
    /// <param name="protect">Page protection (PAGE_* value; default: PAGE_READWRITE).</param>
    /// <param name="type">Kind of the memory: <see cref="MEM_PRIVATE"/>, MEM_MAPPED or MEM_IMAGE.</param>
    /// <param name="name">Description for diagnostics.</param>
    /// <returns>First address of the range, or 0 if it is not free.</returns>
    public uint Allocate(uint addr, uint size, bool commit, uint protect = 0x04, uint type = MEM_PRIVATE, string name = "")
    {
        size = AlignUp(size, Memory.PageSize);
        if (addr == 0)
        {
            addr = this.FindFree(size);
        }
        else
        {
            addr &= ~(Memory.PageSize - 1);
            if (!this.IsFree(addr, size))
            {
                return 0;
            }
        }

        if (addr == 0)
        {
            return 0;
        }

        this.regions.Add(new MemRegion { Base = addr, Size = size, Protect = protect, AllocProtect = protect, Type = type, Name = name });
        this.regions.Sort((a, b) => a.Base.CompareTo(b.Base));
        if (commit)
        {
            this.Mem.Map(addr, size);
        }

        return addr;
    }

    /// <summary>Makes the pages of a reserved range usable.</summary>
    /// <param name="addr">Guest address.</param>
    /// <param name="size">Size in bytes.</param>
    public void Commit(uint addr, uint size) => this.Mem.Map(addr & ~(Memory.PageSize - 1), AlignUp(size + (addr & 0xFFF), Memory.PageSize));

    /// <summary>Takes back the pages of a range; the range stays reserved.</summary>
    /// <param name="addr">Guest address.</param>
    /// <param name="size">Size in bytes.</param>
    public void Decommit(uint addr, uint size) => this.Mem.Unmap(addr & ~(Memory.PageSize - 1), AlignUp(size + (addr & 0xFFF), Memory.PageSize));

    /// <summary>Frees the range that starts at the address.</summary>
    /// <param name="addr">First address of the range.</param>
    /// <returns>False if no range starts at the address.</returns>
    public bool Release(uint addr)
    {
        var r = this.regions.FirstOrDefault(x => x.Base == addr);
        if (r == null)
        {
            return false;
        }

        this.Mem.Unmap(r.Base, r.Size);
        this.regions.Remove(r);
        return true;
    }
}
