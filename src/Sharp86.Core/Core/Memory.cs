using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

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

/// <summary>
/// Flat 4 GB address space of the guest process. The whole range is reserved once in host virtual memory, so a
/// guest address is just an offset from <see cref="Base"/>; the host commits pages only when they are touched.
/// A table of 4 KB guest pages says which pages are mapped (an access to any other page raises
/// <see cref="MemoryFault"/>). All values are little endian, as on x86.
/// </summary>
public sealed unsafe class Memory : IDisposable
{
    /// <summary>Size of a guest page in bytes (4 KB).</summary>
    public const uint PageSize = 0x1000;

    /// <summary>Page state: mapped, without compiled code.</summary>
    public const byte PageMapped = 1;

    /// <summary>Page state: mapped and holds compiled code, so writes raise <see cref="CodeWritten"/>.</summary>
    public const byte PageCode = 2;

    private const ulong Size = 0x1_0000_0000;

    private byte* @base;

    // Page states: 0 = unmapped, 1 = mapped, 2 = mapped and holds compiled code (writes go through CodeWritten).
    private readonly byte* present = (byte*)NativeMemory.AllocZeroed(0x100000);

    private readonly uint hostPage = (uint)Math.Max(Environment.SystemPageSize, (int)PageSize);

    /// <summary>Initializes a new instance of the <see cref="Memory"/> class and reserves the 4 GB address space.</summary>
    public Memory()
    {
        this.@base = (byte*)HostVm.Reserve(Size);
    }

    /// <summary>Finalizes an instance of the <see cref="Memory"/> class.</summary>
    ~Memory() => this.Free();

    /// <summary>Raised after pages were unmapped (the CPU drops its cached code page).</summary>
    public event Action<uint, uint>? Unmapped;

    /// <summary>Raised before a page that holds compiled code is written (argument: page number).</summary>
    public event Action<uint>? CodeWritten;

    /// <summary>Incremented on every Map/Unmap.</summary>
    public int Version { get; private set; }

    /// <summary>Host address of the page state table (one byte per 4 KB page).</summary>
    public byte* PageTable => this.present;

    /// <summary>Host address of guest address 0.</summary>
    public byte* Base => this.@base;

    /// <summary>Marks a mapped page as holding compiled code: writes to it raise <see cref="CodeWritten"/>.</summary>
    /// <param name="page">Page number (guest address divided by <see cref="PageSize"/>).</param>
    public void MarkCode(uint page)
    {
        if (this.present[page] != 0)
        {
            this.present[page] = PageCode;
        }
    }

    /// <summary>Back to a plain mapped page (its compiled code was dropped).</summary>
    /// <param name="page">Page number (guest address divided by <see cref="PageSize"/>).</param>
    public void UnmarkCode(uint page)
    {
        if (this.present[page] == PageCode)
        {
            this.present[page] = PageMapped;
        }
    }

    /// <summary>Releases the host memory of the address space.</summary>
    public void Dispose()
    {
        this.Free();
        GC.SuppressFinalize(this);
    }

    /// <summary>Checks whether the page that contains the address is mapped.</summary>
    /// <param name="addr">Guest address.</param>
    /// <returns>True if the page is mapped.</returns>
    public bool IsMapped(uint addr) => this.present[addr >> 12] != 0;

    /// <summary>Checks whether all pages of a range are mapped.</summary>
    /// <param name="addr">Guest address.</param>
    /// <param name="size">Size in bytes.</param>
    /// <returns>True if every page is mapped; an empty range always is.</returns>
    public bool IsRangeMapped(uint addr, uint size)
    {
        if (size == 0)
        {
            return true;
        }

        ulong last = ((ulong)addr + size - 1) >> 12;
        for (ulong p = addr >> 12; p <= last; p++)
        {
            if (this.present[p] == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Maps all pages touched by a range. New pages read as zero; pages that are already mapped keep their content.</summary>
    /// <param name="addr">Guest address.</param>
    /// <param name="size">Size in bytes.</param>
    public void Map(uint addr, uint size)
    {
        if (size == 0)
        {
            return;
        }

        ulong first = addr >> 12, last = ((ulong)addr + size - 1) >> 12;

        // Commit whole host pages (16 KB on Apple silicon); pages that were never unmapped are zero.
        ulong hFirst = (first << 12) & ~((ulong)this.hostPage - 1);
        ulong hEnd = Math.Min(Size, (((last + 1) << 12) + this.hostPage - 1) & ~((ulong)this.hostPage - 1));
        HostVm.Commit(this.@base + hFirst, hEnd - hFirst);
        for (ulong p = first; p <= last; p++)
        {
            if (this.present[p] == 0)
            {
                this.present[p] = PageMapped;
            }
        }

        this.Version++;
    }

    /// <summary>Unmaps all pages touched by a range; their content is lost.</summary>
    /// <param name="addr">Guest address.</param>
    /// <param name="size">Size in bytes.</param>
    public void Unmap(uint addr, uint size)
    {
        if (size == 0)
        {
            return;
        }

        ulong first = addr >> 12, last = ((ulong)addr + size - 1) >> 12;

        // The content must read as zero when a page is mapped again: whole host pages are given back to the
        // host (cheap, fresh pages are zero), partly covered ones are cleared.
        ulong hFirst = ((first << 12) + this.hostPage - 1) & ~((ulong)this.hostPage - 1);
        ulong hEnd = ((last + 1) << 12) & ~((ulong)this.hostPage - 1);
        if (hEnd > hFirst)
        {
            HostVm.Decommit(this.@base + hFirst, hEnd - hFirst);
        }

        for (ulong p = first; p <= last; p++)
        {
            if (this.present[p] == 0)
            {
                continue;
            }

            this.present[p] = 0;
            ulong o = p << 12;
            if (o < hFirst || o >= hEnd)
            {
                NativeMemory.Clear(this.@base + o, PageSize);
            }
        }

        this.Version++;
        this.Unmapped?.Invoke((uint)first, (uint)last);
    }

    /// <summary>Reads a byte.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>The byte.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Read8(uint a)
    {
        if (this.present[a >> 12] == 0)
        {
            throw Fault(a, false);
        }

        return this.@base[a];
    }

    /// <summary>Reads a 16-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Read16(uint a)
    {
        if ((a & 0xFFF) <= 0xFFE && this.present[a >> 12] != 0)
        {
            return *(ushort*)(this.@base + a);
        }

        return (ushort)(this.Read8(a) | (this.Read8(a + 1) << 8));
    }

    /// <summary>Reads a 32-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Read32(uint a)
    {
        if ((a & 0xFFF) <= 0xFFC && this.present[a >> 12] != 0)
        {
            return *(uint*)(this.@base + a);
        }

        return this.Read32Slow(a);
    }

    /// <summary>Reads a 64-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>The value.</returns>
    public ulong Read64(uint a) => this.Read32(a) | ((ulong)this.Read32(a + 4) << 32);

    /// <summary>Writes a byte.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write8(uint a, byte v)
    {
        if (this.present[a >> 12] != PageMapped)
        {
            this.PrepareWrite(a, 1);
        }

        this.@base[a] = v;
    }

    /// <summary>Writes a 16-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write16(uint a, ushort v)
    {
        if ((a & 0xFFF) > 0xFFE || this.present[a >> 12] != PageMapped)
        {
            this.PrepareWrite(a, 2);
        }

        *(ushort*)(this.@base + a) = v;
    }

    /// <summary>Writes a 32-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write32(uint a, uint v)
    {
        if ((a & 0xFFF) > 0xFFC || this.present[a >> 12] != PageMapped)
        {
            this.PrepareWrite(a, 4);
        }

        *(uint*)(this.@base + a) = v;
    }

    /// <summary>Writes a 64-bit value.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="v">Value to write.</param>
    public void Write64(uint a, ulong v)
    {
        this.Write32(a, (uint)v);
        this.Write32(a + 4, (uint)(v >> 32));
    }

    /// <summary>Copies guest memory into <paramref name="dst"/>.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="dst">Receives the data; its length is the number of bytes to read.</param>
    public void Read(uint a, Span<byte> dst)
    {
        this.Check(a, (ulong)dst.Length, false);
        new ReadOnlySpan<byte>(this.@base + a, dst.Length).CopyTo(dst);
    }

    /// <summary>Copies <paramref name="src"/> into guest memory.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="src">Data to write.</param>
    public void Write(uint a, ReadOnlySpan<byte> src)
    {
        this.Check(a, (ulong)src.Length, true);
        src.CopyTo(new Span<byte>(this.@base + a, src.Length));
    }

    /// <summary>Fills a range with a byte value.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="value">Value to write.</param>
    /// <param name="count">Number of bytes.</param>
    public void Fill(uint a, byte value, uint count)
    {
        this.Check(a, count, true);
        NativeMemory.Fill(this.@base + a, count, value);
    }

    /// <summary>Copies within guest memory; the ranges may overlap (like memmove).</summary>
    /// <param name="dst">Guest address of the target.</param>
    /// <param name="src">Guest address of the source.</param>
    /// <param name="count">Number of bytes.</param>
    public void Copy(uint dst, uint src, uint count)
    {
        if (count == 0)
        {
            return;
        }

        this.Check(src, count, false);
        this.Check(dst, count, true);
        Buffer.MemoryCopy(this.@base + src, this.@base + dst, count, count); // handles overlap like memmove
    }

    /// <summary>Direct read access to mapped guest memory (raises a fault if any page is unmapped).</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="count">Number of bytes.</param>
    /// <returns>The bytes in place, not a copy.</returns>
    public ReadOnlySpan<byte> ReadSpan(uint a, int count)
    {
        this.Check(a, (ulong)count, false);
        return new ReadOnlySpan<byte>(this.@base + a, count);
    }

    /// <summary>Direct access to mapped guest memory for writing (raises a fault if any page is unmapped).</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="count">Number of bytes.</param>
    /// <returns>The bytes in place, not a copy.</returns>
    public Span<byte> Span(uint a, int count)
    {
        this.Check(a, (ulong)count, true);
        return new Span<byte>(this.@base + a, count);
    }

    /// <summary>Reads a range into a new array.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="count">Number of bytes.</param>
    /// <returns>The bytes.</returns>
    public byte[] ReadBytes(uint a, int count)
    {
        var b = new byte[count];
        this.Read(a, b);
        return b;
    }

    // ---- Strings: "ANSI" is handled internally as lossless Latin-1 (1 byte = 1 char) ----

    /// <summary>Determines the length of a NUL-terminated byte string.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>Length in bytes, without the NUL.</returns>
    public int StrLen(uint a)
    {
        int n = 0;
        while (this.Read8(a + (uint)n) != 0)
        {
            n++;
        }

        return n;
    }

    /// <summary>Determines the length of a NUL-terminated UTF-16 string.</summary>
    /// <param name="a">Guest address.</param>
    /// <returns>Length in characters, without the NUL.</returns>
    public int WcsLen(uint a)
    {
        int n = 0;
        while (this.Read16(a + (uint)(n * 2)) != 0)
        {
            n++;
        }

        return n;
    }

    /// <summary>Reads a byte string as Latin-1 up to the NUL or <paramref name="max"/> characters.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="max">Maximum number of characters.</param>
    /// <returns>The string; empty for address 0.</returns>
    public string ReadAnsi(uint a, int max = int.MaxValue)
    {
        if (a == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < max; i++)
        {
            byte b = this.Read8(a + (uint)i);
            if (b == 0)
            {
                break;
            }

            sb.Append((char)b);
        }

        return sb.ToString();
    }

    /// <summary>Reads a UTF-16 string up to the NUL or <paramref name="max"/> characters.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="max">Maximum number of characters.</param>
    /// <returns>The string; empty for address 0.</returns>
    public string ReadUtf16(uint a, int max = int.MaxValue)
    {
        if (a == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < max; i++)
        {
            ushort c = this.Read16(a + (uint)(i * 2));
            if (c == 0)
            {
                break;
            }

            sb.Append((char)c);
        }

        return sb.ToString();
    }

    /// <summary>Writes a string as Latin-1 (other characters become '?'), with a NUL at the end if <paramref name="terminate"/> is set.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="s">String to write.</param>
    /// <param name="terminate">Write a NUL after the string.</param>
    public void WriteAnsi(uint a, string s, bool terminate = true)
    {
        for (int i = 0; i < s.Length; i++)
        {
            this.Write8(a + (uint)i, (byte)(s[i] > 0xFF ? '?' : s[i]));
        }

        if (terminate)
        {
            this.Write8(a + (uint)s.Length, 0);
        }
    }

    /// <summary>Writes a string as UTF-16, with a NUL at the end if <paramref name="terminate"/> is set.</summary>
    /// <param name="a">Guest address.</param>
    /// <param name="s">String to write.</param>
    /// <param name="terminate">Write a NUL after the string.</param>
    public void WriteUtf16(uint a, string s, bool terminate = true)
    {
        for (int i = 0; i < s.Length; i++)
        {
            this.Write16(a + (uint)(i * 2), s[i]);
        }

        if (terminate)
        {
            this.Write16(a + (uint)(s.Length * 2), 0);
        }
    }

    // ------------------------------------------------------------------ private helpers

    /// <summary>Slow path of every write: raises the fault for unmapped pages and reports writes to code pages.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void PrepareWrite(uint a, uint count)
    {
        ulong last = ((ulong)a + count - 1) >> 12;
        if (last > 0xFFFFF)
        {
            throw Fault(0, true);
        }

        for (ulong p = a >> 12; p <= last; p++)
        {
            byte st = this.present[p];
            if (st == 0)
            {
                throw Fault(Math.Max(a, (uint)(p << 12)), true);
            }

            if (st == PageCode)
            {
                this.CodeWritten?.Invoke((uint)p);
                this.present[p] = PageMapped;
            }
        }
    }

    private void Free()
    {
        if (this.@base == null)
        {
            return;
        }

        HostVm.Release(this.@base, Size);
        NativeMemory.Free(this.present);
        this.@base = null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Exception Fault(uint a, bool write) => new MemoryFault(a, write);

    private uint Read32Slow(uint a) => this.Read16(a) | ((uint)this.Read16(a + 2) << 16);

    /// <summary>Checks that a range is mapped and raises the fault for its first unmapped byte otherwise.</summary>
    private void Check(uint a, ulong count, bool write)
    {
        if (count == 0)
        {
            return;
        }

        if (write)
        {
            this.PrepareWrite(a, (uint)count);
            return;
        }

        ulong last = (a + count - 1) >> 12;
        if (last > 0xFFFFF)
        {
            throw Fault(0, write);
        }

        for (ulong p = a >> 12; p <= last; p++)
        {
            if (this.present[p] == 0)
            {
                throw Fault(Math.Max(a, (uint)(p << 12)), write);
            }
        }
    }
}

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
