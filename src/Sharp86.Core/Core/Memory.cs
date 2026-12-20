using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Sharp86.Core;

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

    // Page states: 0 = unmapped, 1 = mapped, 2 = mapped and holds compiled code (writes go through CodeWritten).
    private readonly byte* present = (byte*)NativeMemory.AllocZeroed(0x100000);

    private readonly uint hostPage = (uint)Math.Max(Environment.SystemPageSize, (int)PageSize);

    private byte* @base;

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

    /// <summary>Gets a number that is incremented on every Map/Unmap.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the host address of the page state table (one byte per 4 KB page).</summary>
    public byte* PageTable => this.present;

    /// <summary>Gets the host address of guest address 0.</summary>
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

    /// <summary>Writes a 16-bit value, unless the address is 0 (optional output parameter).</summary>
    /// <param name="a">Guest address, or 0.</param>
    /// <param name="v">Value to write.</param>
    public void WriteOptional16(uint a, ushort v)
    {
        if (a != 0)
        {
            this.Write16(a, v);
        }
    }

    /// <summary>Writes a 32-bit value, unless the address is 0 (optional output parameter).</summary>
    /// <param name="a">Guest address, or 0.</param>
    /// <param name="v">Value to write.</param>
    public void WriteOptional32(uint a, uint v)
    {
        if (a != 0)
        {
            this.Write32(a, v);
        }
    }

    /// <summary>Writes a 64-bit value, unless the address is 0 (optional output parameter).</summary>
    /// <param name="a">Guest address, or 0.</param>
    /// <param name="v">Value to write.</param>
    public void WriteOptional64(uint a, ulong v)
    {
        if (a != 0)
        {
            this.Write64(a, v);
        }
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Exception Fault(uint a, bool write) => new MemoryFault(a, write);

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
