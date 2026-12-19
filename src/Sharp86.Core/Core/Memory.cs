using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Sharp86.Core;

/// <summary>Access to an unmapped address in the emulated 32-bit address space.</summary>
public sealed class MemoryFault(uint address, bool write)
    : Exception($"Memory access fault while {(write ? "writing" : "reading")} at address 0x{address:X8}")
{
    public uint Address { get; } = address;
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
    public const uint PageSize = 0x1000;
    const ulong Size = 0x1_0000_0000;

    byte* _base;
    // Page states: 0 = unmapped, 1 = mapped, 2 = mapped and holds compiled code (writes go through CodeWritten).
    readonly byte* _present = (byte*)NativeMemory.AllocZeroed(0x100000);
    public const byte PageMapped = 1;
    public const byte PageCode = 2;
    readonly uint _hostPage = (uint)Math.Max(Environment.SystemPageSize, (int)PageSize);

    /// <summary>Incremented on every Map/Unmap.</summary>
    public int Version { get; private set; }
    /// <summary>Raised after pages were unmapped (the CPU drops its cached code page).</summary>
    public event Action<uint, uint>? Unmapped;
    /// <summary>Raised before a page that holds compiled code is written (argument: page number).</summary>
    public event Action<uint>? CodeWritten;

    /// <summary>Host address of the page state table (one byte per 4 KB page).</summary>
    public byte* PageTable => _present;

    /// <summary>Marks a mapped page as holding compiled code: writes to it raise <see cref="CodeWritten"/>.</summary>
    public void MarkCode(uint page)
    {
        if (_present[page] != 0)
        {
            _present[page] = PageCode;
        }
    }
    /// <summary>Back to a plain mapped page (its compiled code was dropped).</summary>
    public void UnmarkCode(uint page)
    {
        if (_present[page] == PageCode)
        {
            _present[page] = PageMapped;
        }
    }

    /// <summary>Slow path of every write: raises the fault for unmapped pages and reports writes to code pages.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    void PrepareWrite(uint a, uint count)
    {
        ulong last = ((ulong)a + count - 1) >> 12;
        if (last > 0xFFFFF)
        {
            throw Fault(0, true);
        }

        for (ulong p = a >> 12; p <= last; p++)
        {
            byte st = _present[p];
            if (st == 0)
            {
                throw Fault(Math.Max(a, (uint)(p << 12)), true);
            }

            if (st == PageCode)
            {
                CodeWritten?.Invoke((uint)p);
                _present[p] = PageMapped;
            }
        }
    }

    /// <summary>Host address of guest address 0.</summary>
    public byte* Base => _base;

    public Memory()
    {
        _base = (byte*)HostVm.Reserve(Size);
    }

    ~Memory() => Free();
    public void Dispose()
    {
        Free();
        GC.SuppressFinalize(this);
    }

    void Free()
    {
        if (_base == null)
        {
            return;
        }

        HostVm.Release(_base, Size);
        NativeMemory.Free(_present);
        _base = null;
    }

    public bool IsMapped(uint addr) => _present[addr >> 12] != 0;

    public bool IsRangeMapped(uint addr, uint size)
    {
        if (size == 0)
        {
            return true;
        }

        ulong last = ((ulong)addr + size - 1) >> 12;
        for (ulong p = addr >> 12; p <= last; p++)
        {
            if (_present[p] == 0)
            {
                return false;
            }
        }

        return true;
    }

    public void Map(uint addr, uint size)
    {
        if (size == 0)
        {
            return;
        }

        ulong first = addr >> 12, last = ((ulong)addr + size - 1) >> 12;
        // Commit whole host pages (16 KB on Apple silicon); pages that were never unmapped are zero.
        ulong hFirst = (first << 12) & ~((ulong)_hostPage - 1);
        ulong hEnd = Math.Min(Size, ((last + 1) << 12) + _hostPage - 1 & ~((ulong)_hostPage - 1));
        HostVm.Commit(_base + hFirst, hEnd - hFirst);
        for (ulong p = first; p <= last; p++)
        {
            if (_present[p] == 0)
            {
                _present[p] = PageMapped;
            }
        }

        Version++;
    }

    public void Unmap(uint addr, uint size)
    {
        if (size == 0)
        {
            return;
        }

        ulong first = addr >> 12, last = ((ulong)addr + size - 1) >> 12;
        // The content must read as zero when a page is mapped again: whole host pages are given back to the
        // host (cheap, fresh pages are zero), partly covered ones are cleared.
        ulong hFirst = ((first << 12) + _hostPage - 1) & ~((ulong)_hostPage - 1);
        ulong hEnd = ((last + 1) << 12) & ~((ulong)_hostPage - 1);
        if (hEnd > hFirst)
        {
            HostVm.Decommit(_base + hFirst, hEnd - hFirst);
        }

        for (ulong p = first; p <= last; p++)
        {
            if (_present[p] == 0)
            {
                continue;
            }

            _present[p] = 0;
            ulong o = p << 12;
            if (o < hFirst || o >= hEnd)
            {
                NativeMemory.Clear(_base + o, PageSize);
            }
        }
        Version++;
        Unmapped?.Invoke((uint)first, (uint)last);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static Exception Fault(uint a, bool write) => new MemoryFault(a, write);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Read8(uint a)
    {
        if (_present[a >> 12] == 0)
        {
            throw Fault(a, false);
        }

        return _base[a];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort Read16(uint a)
    {
        if ((a & 0xFFF) <= 0xFFE && _present[a >> 12] != 0)
        {
            return *(ushort*)(_base + a);
        }

        return (ushort)(Read8(a) | Read8(a + 1) << 8);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Read32(uint a)
    {
        if ((a & 0xFFF) <= 0xFFC && _present[a >> 12] != 0)
        {
            return *(uint*)(_base + a);
        }

        return Read32Slow(a);
    }

    uint Read32Slow(uint a) => Read16(a) | (uint)Read16(a + 2) << 16;

    public ulong Read64(uint a) => Read32(a) | (ulong)Read32(a + 4) << 32;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write8(uint a, byte v)
    {
        if (_present[a >> 12] != PageMapped)
        {
            PrepareWrite(a, 1);
        }

        _base[a] = v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write16(uint a, ushort v)
    {
        if ((a & 0xFFF) > 0xFFE || _present[a >> 12] != PageMapped)
        {
            PrepareWrite(a, 2);
        }

        *(ushort*)(_base + a) = v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write32(uint a, uint v)
    {
        if ((a & 0xFFF) > 0xFFC || _present[a >> 12] != PageMapped)
        {
            PrepareWrite(a, 4);
        }

        *(uint*)(_base + a) = v;
    }

    public void Write64(uint a, ulong v)
    {
        Write32(a, (uint)v);
        Write32(a + 4, (uint)(v >> 32));
    }

    /// <summary>Checks that a range is mapped and raises the fault for its first unmapped byte otherwise.</summary>
    void Check(uint a, ulong count, bool write)
    {
        if (count == 0)
        {
            return;
        }

        if (write)
        {
            PrepareWrite(a, (uint)count);
            return;
        }
        ulong last = (a + count - 1) >> 12;
        if (last > 0xFFFFF)
        {
            throw Fault(0, write);
        }

        for (ulong p = a >> 12; p <= last; p++)
        {
            if (_present[p] == 0)
            {
                throw Fault(Math.Max(a, (uint)(p << 12)), write);
            }
        }
    }

    public void Read(uint a, Span<byte> dst)
    {
        Check(a, (ulong)dst.Length, false);
        new ReadOnlySpan<byte>(_base + a, dst.Length).CopyTo(dst);
    }

    public void Write(uint a, ReadOnlySpan<byte> src)
    {
        Check(a, (ulong)src.Length, true);
        src.CopyTo(new Span<byte>(_base + a, src.Length));
    }

    public void Fill(uint a, byte value, uint count)
    {
        Check(a, count, true);
        NativeMemory.Fill(_base + a, count, value);
    }

    public void Copy(uint dst, uint src, uint count)
    {
        if (count == 0)
        {
            return;
        }

        Check(src, count, false);
        Check(dst, count, true);
        Buffer.MemoryCopy(_base + src, _base + dst, count, count); // handles overlap like memmove
    }

    /// <summary>Direct read access to mapped guest memory (raises a fault if any page is unmapped).</summary>
    public ReadOnlySpan<byte> ReadSpan(uint a, int count)
    {
        Check(a, (ulong)count, false);
        return new ReadOnlySpan<byte>(_base + a, count);
    }

    /// <summary>Direct access to mapped guest memory for writing (raises a fault if any page is unmapped).</summary>
    public Span<byte> Span(uint a, int count)
    {
        Check(a, (ulong)count, true);
        return new Span<byte>(_base + a, count);
    }

    public byte[] ReadBytes(uint a, int count)
    {
        var b = new byte[count];
        Read(a, b);
        return b;
    }

    // ---- Strings: "ANSI" is handled internally as lossless Latin-1 (1 byte = 1 char) ----

    public int StrLen(uint a)
    {
        int n = 0;
        while (Read8(a + (uint)n) != 0)
        {
            n++;
        }

        return n;
    }
    public int WcsLen(uint a)
    {
        int n = 0;
        while (Read16(a + (uint)(n * 2)) != 0)
        {
            n++;
        }

        return n;
    }

    public string ReadAnsi(uint a, int max = int.MaxValue)
    {
        if (a == 0)
        {
            return "";
        }

        var sb = new StringBuilder();
        for (int i = 0; i < max; i++)
        {
            byte b = Read8(a + (uint)i);
            if (b == 0)
            {
                break;
            }

            sb.Append((char)b);
        }
        return sb.ToString();
    }

    public string ReadUtf16(uint a, int max = int.MaxValue)
    {
        if (a == 0)
        {
            return "";
        }

        var sb = new StringBuilder();
        for (int i = 0; i < max; i++)
        {
            ushort c = Read16(a + (uint)(i * 2));
            if (c == 0)
            {
                break;
            }

            sb.Append((char)c);
        }
        return sb.ToString();
    }

    public void WriteAnsi(uint a, string s, bool terminate = true)
    {
        for (int i = 0; i < s.Length; i++)
        {
            Write8(a + (uint)i, (byte)(s[i] > 0xFF ? '?' : s[i]));
        }

        if (terminate)
        {
            Write8(a + (uint)s.Length, 0);
        }
    }

    public void WriteUtf16(uint a, string s, bool terminate = true)
    {
        for (int i = 0; i < s.Length; i++)
        {
            Write16(a + (uint)(i * 2), s[i]);
        }

        if (terminate)
        {
            Write16(a + (uint)(s.Length * 2), 0);
        }
    }
}

public sealed class MemRegion
{
    public uint Base;
    public uint Size;
    public uint Protect;
    public uint AllocProtect;
    public uint Type;
    public string Name = "";
    public uint End => Base + Size;
}

/// <summary>Manages reserved ranges (VirtualAlloc semantics) on top of the flat memory.</summary>
public sealed class AddressSpace(Memory mem)
{
    public const uint MEM_COMMIT = 0x1000;
    public const uint MEM_RESERVE = 0x2000;
    public const uint MEM_FREE = 0x10000;
    public const uint MEM_PRIVATE = 0x20000;
    public const uint MEM_MAPPED = 0x40000;
    public const uint MEM_IMAGE = 0x1000000;
    public const uint Granularity = 0x10000;

    public Memory Mem { get; } = mem;
    readonly List<MemRegion> _regions = [];
    public IReadOnlyList<MemRegion> Regions => _regions;

    public static uint AlignUp(uint v, uint a) => (uint)(((ulong)v + a - 1) & ~((ulong)a - 1));

    public MemRegion? Find(uint addr)
    {
        foreach (var r in _regions)
        {
            if (addr >= r.Base && (ulong)addr < (ulong)r.Base + r.Size)
            {
                return r;
            }
        }

        return null;
    }

    public bool IsFree(uint b, uint size)
    {
        ulong e = (ulong)b + size;
        if (e > 0x7FFF0000UL || b < 0x10000)
        {
            return false;
        }

        foreach (var r in _regions)
        {
            if (b < (ulong)r.Base + r.Size && e > r.Base)
            {
                return false;
            }
        }

        return true;
    }

    public uint FindFree(uint size, uint hint = 0x10000)
    {
        uint cand = AlignUp(Math.Max(hint, 0x10000), Granularity);
        size = AlignUp(size, Memory.PageSize);
        while ((ulong)cand + size <= 0x7FFF0000UL)
        {
            MemRegion? hit = null;
            foreach (var r in _regions)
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
    public uint Allocate(uint addr, uint size, bool commit, uint protect = 0x04, uint type = MEM_PRIVATE, string name = "")
    {
        size = AlignUp(size, Memory.PageSize);
        if (addr == 0)
        {
            addr = FindFree(size);
        }
        else
        {
            addr &= ~(Memory.PageSize - 1);
            if (!IsFree(addr, size))
            {
                return 0;
            }
        }
        if (addr == 0)
        {
            return 0;
        }

        _regions.Add(new MemRegion { Base = addr, Size = size, Protect = protect, AllocProtect = protect, Type = type, Name = name });
        _regions.Sort((a, b) => a.Base.CompareTo(b.Base));
        if (commit)
        {
            Mem.Map(addr, size);
        }

        return addr;
    }

    public void Commit(uint addr, uint size) => Mem.Map(addr & ~(Memory.PageSize - 1), AlignUp(size + (addr & 0xFFF), Memory.PageSize));
    public void Decommit(uint addr, uint size) => Mem.Unmap(addr & ~(Memory.PageSize - 1), AlignUp(size + (addr & 0xFFF), Memory.PageSize));

    public bool Release(uint addr)
    {
        var r = _regions.FirstOrDefault(x => x.Base == addr);
        if (r == null)
        {
            return false;
        }

        Mem.Unmap(r.Base, r.Size);
        _regions.Remove(r);
        return true;
    }
}

/// <summary>Simple first-fit heap in guest memory (for HeapAlloc, malloc, LocalAlloc …).</summary>
public sealed class Heap(AddressSpace space, string name)
{
    readonly SortedDictionary<uint, uint> _free = new();   // address -> size
    readonly Dictionary<uint, uint> _used = new();          // address -> size (aligned)
    readonly Dictionary<uint, uint> _requested = new();     // address -> requested size
    public string Name { get; } = name;

    public uint Alloc(uint size, bool zero = false)
    {
        uint need = Math.Max(16u, AddressSpace.AlignUp(size, 16));
        uint found = 0, foundSize = 0;
        foreach (var kv in _free)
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
            uint seg = space.Allocate(0, segSize, true, 0x04, AddressSpace.MEM_PRIVATE, "heap:" + Name);
            if (seg == 0)
            {
                return 0;
            }
            // keep the first 16 bytes free so that no block starts at a segment boundary
            AddFree(seg + 16, segSize - 16);
            return Alloc(size, zero);
        }
        _free.Remove(found);
        if (foundSize - need >= 32)
        {
            _free[found + need] = foundSize - need;
        }
        else
        {
            need = foundSize;
        }

        _used[found] = need;
        _requested[found] = size;
        if (zero)
        {
            space.Mem.Fill(found, 0, need);
        }

        return found;
    }

    void AddFree(uint addr, uint size)
    {
        // merge with neighbours
        uint end = addr + size;
        if (_free.TryGetValue(end, out uint nextSize))
        {
            _free.Remove(end);
            size += nextSize;
        }
        foreach (var kv in _free)
        {
            if (kv.Key + kv.Value == addr)
            {
                _free[kv.Key] = kv.Value + size;
                return;
            }
            if (kv.Key > addr)
            {
                break;
            }
        }
        _free[addr] = size;
    }

    public bool Owns(uint addr) => _used.ContainsKey(addr);

    public bool Free(uint addr)
    {
        if (addr == 0)
        {
            return true;
        }

        if (!_used.Remove(addr, out uint size))
        {
            return false;
        }

        _requested.Remove(addr);
        AddFree(addr, size);
        return true;
    }

    public uint Size(uint addr) => _requested.TryGetValue(addr, out var s) ? s : 0xFFFFFFFF;

    public uint ReAlloc(uint addr, uint size, bool zero = false)
    {
        if (addr == 0)
        {
            return Alloc(size, zero);
        }

        if (!_used.TryGetValue(addr, out uint cap))
        {
            return 0;
        }

        uint old = _requested[addr];
        if (size <= cap)
        {
            _requested[addr] = size;
            if (zero && size > old)
            {
                space.Mem.Fill(addr + old, 0, size - old);
            }

            return addr;
        }
        uint n = Alloc(size, zero);
        if (n == 0)
        {
            return 0;
        }

        space.Mem.Copy(n, addr, Math.Min(old, size));
        Free(addr);
        return n;
    }
}
