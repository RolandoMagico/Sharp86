namespace Sharp86.Core;

/// <summary>Simple first-fit heap in guest memory (for HeapAlloc, malloc, LocalAlloc …).</summary>
/// <param name="space">Address space from which the heap takes its memory.</param>
/// <param name="name">Name of the heap.</param>
public sealed class Heap(AddressSpace space, string name)
{
    private readonly SortedDictionary<uint, uint> free = new();   // address -> size
    private readonly Dictionary<uint, uint> used = new();          // address -> size (aligned)
    private readonly Dictionary<uint, uint> requested = new();     // address -> requested size

    /// <summary>Gets the name of the heap (shown in the names of its memory ranges).</summary>
    public string Name { get; } = name;

    /// <summary>Allocates a block, aligned to 16 bytes.</summary>
    /// <param name="size">Size in bytes.</param>
    /// <param name="zero">Fill the block with zeros.</param>
    /// <returns>Guest address of the block, or 0 if the address space is exhausted.</returns>
    public uint Alloc(uint size, bool zero = false)
    {
        uint need = Math.Max(16u, AddressSpace.AlignUp(size, 16));
        uint found = 0, foundSize = 0;
        foreach (var kv in this.free)
        {
            if (kv.Value >= need)
            {
                found = kv.Key;
                foundSize = kv.Value;
                break;
            }
        }

        if (found == 0)
        {
            uint segSize = AddressSpace.AlignUp(Math.Max(need + 64, 1u << 20), AddressSpace.Granularity);
            uint seg = space.Allocate(0, segSize, true, 0x04, AddressSpace.MEM_PRIVATE, "heap:" + this.Name);
            if (seg == 0)
            {
                return 0;
            }

            // keep the first 16 bytes free so that no block starts at a segment boundary
            this.AddFree(seg + 16, segSize - 16);
            return this.Alloc(size, zero);
        }

        this.free.Remove(found);
        if (foundSize - need >= 32)
        {
            this.free[found + need] = foundSize - need;
        }
        else
        {
            need = foundSize;
        }

        this.used[found] = need;
        this.requested[found] = size;
        if (zero)
        {
            space.Mem.Fill(found, 0, need);
        }

        return found;
    }

    /// <summary>Checks whether the address is the start of an allocated block.</summary>
    /// <param name="addr">Address to check.</param>
    /// <returns>True if a block starts at the address.</returns>
    public bool Owns(uint addr) => this.used.ContainsKey(addr);

    /// <summary>Frees a block.</summary>
    /// <param name="addr">Address of the block.</param>
    /// <returns>False if the address is not an allocated block (address 0 is allowed).</returns>
    public bool Free(uint addr)
    {
        if (addr == 0)
        {
            return true;
        }

        if (!this.used.Remove(addr, out uint size))
        {
            return false;
        }

        this.requested.Remove(addr);
        this.AddFree(addr, size);
        return true;
    }

    /// <summary>Determines the requested size of a block.</summary>
    /// <param name="addr">Address of the block.</param>
    /// <returns>Size in bytes, or 0xFFFFFFFF if the address is not an allocated block (as HeapSize returns).</returns>
    public uint Size(uint addr) => this.requested.TryGetValue(addr, out var s) ? s : 0xFFFFFFFF;

    /// <summary>Changes the size of a block.</summary>
    /// <param name="addr">Address of the block; 0 = allocate a new one.</param>
    /// <param name="size">New size in bytes.</param>
    /// <param name="zero">Fill the added part with zeros.</param>
    /// <returns>New address of the block (it may move), or 0 on failure.</returns>
    public uint ReAlloc(uint addr, uint size, bool zero = false)
    {
        if (addr == 0)
        {
            return this.Alloc(size, zero);
        }

        if (!this.used.TryGetValue(addr, out uint cap))
        {
            return 0;
        }

        uint old = this.requested[addr];
        if (size <= cap)
        {
            this.requested[addr] = size;
            if (zero && size > old)
            {
                space.Mem.Fill(addr + old, 0, size - old);
            }

            return addr;
        }

        uint n = this.Alloc(size, zero);
        if (n == 0)
        {
            return 0;
        }

        space.Mem.Copy(n, addr, Math.Min(old, size));
        this.Free(addr);
        return n;
    }

    private void AddFree(uint addr, uint size)
    {
        // merge with neighbours
        uint end = addr + size;
        if (this.free.TryGetValue(end, out uint nextSize))
        {
            this.free.Remove(end);
            size += nextSize;
        }

        foreach (var kv in this.free)
        {
            if (kv.Key + kv.Value == addr)
            {
                this.free[kv.Key] = kv.Value + size;
                return;
            }

            if (kv.Key > addr)
            {
                break;
            }
        }

        this.free[addr] = size;
    }
}
