using System.Buffers.Binary;
using System.Text;
using Sharp86.Core;

namespace Sharp86.Loader;

/// <summary>One imported function of a PE file.</summary>
public sealed class PeImport
{
    /// <summary>Name of the DLL as written in the import table.</summary>
    public required string Dll;

    /// <summary>Name of the function; null = import by <see cref="Ordinal"/>.</summary>
    public string? Name;

    /// <summary>Ordinal of the function, if it is imported by number.</summary>
    public ushort Ordinal;

    /// <summary>Absolute address of the IAT entry that receives the function's address.</summary>
    public uint IatAddress;

    /// <summary>True for delay-load imports: resolved at the first call by the program's own helper (LoadLibrary + GetProcAddress).</summary>
    public bool Delay;

    /// <summary>Formats the import as "dll!name" or "dll!#ordinal".</summary>
    /// <returns>The text.</returns>
    public override string ToString() => this.Name != null ? $"{this.Dll}!{this.Name}" : $"{this.Dll}!#{this.Ordinal}";
}

/// <summary>One entry of the section table of a PE file.</summary>
public sealed class PeSection
{
    /// <summary>Name of the section, e.g. ".text".</summary>
    public required string Name;

    /// <summary>Address of the section relative to the image base.</summary>
    public uint VirtualAddress;

    /// <summary>Size of the section in memory.</summary>
    public uint VirtualSize;

    /// <summary>Position of the section's data in the file.</summary>
    public uint RawOffset;

    /// <summary>Size of the section's data in the file.</summary>
    public uint RawSize;

    /// <summary>Section flags (IMAGE_SCN_*).</summary>
    public uint Characteristics;
}

/// <summary>Reads a PE32 file (Windows x86) and maps it into the emulated address space.</summary>
public sealed class PeImage
{
    /// <summary>Gets the address at which the image is loaded (the preferred base until it is mapped).</summary>
    public uint ImageBase { get; private set; }

    /// <summary>Gets the base address requested in the file.</summary>
    public uint PreferredBase { get; private set; }

    /// <summary>Gets the size of the mapped image in bytes.</summary>
    public uint SizeOfImage { get; private set; }

    /// <summary>Gets the address of the entry point relative to the image base.</summary>
    public uint EntryPointRva { get; private set; }

    /// <summary>Gets the subsystem (2 = GUI, 3 = console).</summary>
    public ushort Subsystem { get; private set; }

    /// <summary>Gets the file flags (IMAGE_FILE_*).</summary>
    public ushort Characteristics { get; private set; }

    /// <summary>Gets the stack size to reserve for the main thread.</summary>
    public uint StackReserve { get; private set; }

    /// <summary>Gets the stack size to commit at the start.</summary>
    public uint StackCommit { get; private set; }

    /// <summary>Gets the sections of the file.</summary>
    public List<PeSection> Sections { get; } = [];

    /// <summary>Gets the imported functions.</summary>
    public List<PeImport> Imports { get; } = [];

    /// <summary>Delay-load imports (IMAGE_DIRECTORY_ENTRY_DELAY_IMPORT); informational only.</summary>
    public List<PeImport> DelayImports { get; } = [];

    /// <summary>Gets the address of the TLS directory relative to the image base; 0 = none.</summary>
    public uint TlsDirRva { get; private set; }

    /// <summary>Gets the address of the export directory relative to the image base; 0 = none.</summary>
    public uint ExportDirRva { get; private set; }

    /// <summary>Gets a value indicating whether the file is a DLL.</summary>
    public bool IsDll => (this.Characteristics & 0x2000) != 0;

    private readonly byte[] file;
    private readonly uint[] dirRva = new uint[16];
    private readonly uint[] dirSize = new uint[16];
    private uint sizeOfHeaders;

    /// <summary>Initializes a new instance of the <see cref="PeImage"/> class and reads the headers of the file.</summary>
    /// <param name="file">Content of the file.</param>
    public PeImage(byte[] file)
    {
        this.file = file;
        if (file.Length < 0x40 || file[0] != 'M' || file[1] != 'Z')
        {
            throw new BadImageFormatException("No MZ signature – not a Windows EXE.");
        }

        int pe = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(0x3C));
        if (pe <= 0 || pe + 24 > file.Length || BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(pe)) != 0x00004550)
        {
            throw new BadImageFormatException("No PE signature (possibly a plain DOS program).");
        }

        ushort machine = this.U16(pe + 4);
        if (machine == 0x8664)
        {
            throw new BadImageFormatException("This is a 64-bit EXE (x64). Only 32-bit x86 programs are supported.");
        }

        if (machine != 0x014C)
        {
            throw new BadImageFormatException($"Unsupported architecture 0x{machine:X4} (expected i386 = 0x014C).");
        }

        int nSections = this.U16(pe + 6);
        int optSize = this.U16(pe + 20);
        this.Characteristics = this.U16(pe + 22);
        int opt = pe + 24;
        if (this.U16(opt) != 0x10B)
        {
            throw new BadImageFormatException("Optional header is not PE32.");
        }

        this.EntryPointRva = this.U32(opt + 16);
        this.PreferredBase = this.ImageBase = this.U32(opt + 28);
        this.SizeOfImage = this.U32(opt + 56);
        this.sizeOfHeaders = this.U32(opt + 60);
        this.Subsystem = this.U16(opt + 68);
        this.StackReserve = this.U32(opt + 72);
        this.StackCommit = this.U32(opt + 76);
        uint nDirs = Math.Min(this.U32(opt + 92), 16);
        for (int i = 0; i < nDirs; i++)
        {
            this.dirRva[i] = this.U32(opt + 96 + (i * 8));
            this.dirSize[i] = this.U32(opt + 100 + (i * 8));
        }

        this.ExportDirRva = this.dirRva[0];
        this.TlsDirRva = this.dirRva[9];

        int sec = opt + optSize;
        for (int i = 0; i < nSections; i++, sec += 40)
        {
            var name = Encoding.ASCII.GetString(this.file, sec, 8).TrimEnd('\0');
            this.Sections.Add(new PeSection
            {
                Name = name,
                VirtualSize = this.U32(sec + 8),
                VirtualAddress = this.U32(sec + 12),
                RawSize = this.U32(sec + 16),
                RawOffset = this.U32(sec + 20),
                Characteristics = this.U32(sec + 36),
            });
        }
    }

    private ushort U16(int off) => BinaryPrimitives.ReadUInt16LittleEndian(this.file.AsSpan(off));

    private uint U32(int off) => BinaryPrimitives.ReadUInt32LittleEndian(this.file.AsSpan(off));

    /// <summary>Maps headers and sections, relocates if necessary and collects the imports.</summary>
    /// <param name="space">Address space in which to load the image.</param>
    /// <param name="name">File name, used to describe the memory range.</param>
    public void Map(AddressSpace space, string name)
    {
        uint size = AddressSpace.AlignUp(this.SizeOfImage, Memory.PageSize);
        uint b = space.Allocate(this.PreferredBase, size, true, 0x40, AddressSpace.MEM_IMAGE, name);
        if (b == 0)
        {
            if (this.dirRva[5] == 0 || (this.Characteristics & 0x0001) != 0)
            {
                throw new BadImageFormatException($"Image cannot be loaded at 0x{this.PreferredBase:X8} and has no relocations.");
            }

            b = space.Allocate(0, size, true, 0x40, AddressSpace.MEM_IMAGE, name);
        }

        this.ImageBase = b;
        var mem = space.Mem;
        mem.Write(b, this.file.AsSpan(0, (int)Math.Min(this.sizeOfHeaders, (uint)this.file.Length)));
        foreach (var s in this.Sections)
        {
            uint n = s.VirtualSize == 0 ? s.RawSize : Math.Min(s.RawSize, s.VirtualSize);
            if (s.RawOffset != 0 && n > 0 && s.RawOffset < this.file.Length)
            {
                mem.Write(b + s.VirtualAddress, this.file.AsSpan((int)s.RawOffset, (int)Math.Min(n, (uint)this.file.Length - s.RawOffset)));
            }
        }

        if (this.ImageBase != this.PreferredBase)
        {
            this.ApplyRelocations(mem, this.ImageBase - this.PreferredBase);
        }

        this.ReadImports(mem);
        this.ReadDelayImports(mem);
    }

    private void ApplyRelocations(Memory mem, uint delta)
    {
        uint p = this.ImageBase + this.dirRva[5], end = p + this.dirSize[5];
        while (p < end)
        {
            uint pageRva = mem.Read32(p), blockSize = mem.Read32(p + 4);
            if (blockSize < 8)
            {
                break;
            }

            for (uint e = p + 8; e < p + blockSize; e += 2)
            {
                ushort entry = mem.Read16(e);
                int type = entry >> 12;
                uint addr = this.ImageBase + pageRva + (uint)(entry & 0xFFF);
                switch (type)
                {
                    case 0: break;
                    case 3: mem.Write32(addr, mem.Read32(addr) + delta); break;
                    case 1: mem.Write16(addr, (ushort)(mem.Read16(addr) + (delta >> 16))); break;
                    case 2: mem.Write16(addr, (ushort)(mem.Read16(addr) + delta)); break;
                    default: throw new BadImageFormatException($"Relocation type {type} not supported");
                }
            }

            p += blockSize;
        }
    }

    /// <summary>
    /// Reads the delay-load descriptors (ImgDelayDescr, 32 bytes). With attribute bit 0 the fields are RVAs,
    /// otherwise (old Visual C++ 6 binaries) absolute addresses.
    /// </summary>
    private void ReadDelayImports(Memory mem)
    {
        if (this.dirRva[13] == 0)
        {
            return;
        }

        try
        {
            for (uint d = this.ImageBase + this.dirRva[13]; ; d += 32)
            {
                uint attrs = mem.Read32(d), nameRef = mem.Read32(d + 4), iatRef = mem.Read32(d + 12), intRef = mem.Read32(d + 16);
                if (nameRef == 0)
                {
                    break;
                }

                uint Va(uint v) => (attrs & 1) != 0 ? this.ImageBase + v : v;
                string dll = mem.ReadAnsi(Va(nameRef));
                for (uint i = 0; ; i++)
                {
                    uint entry = mem.Read32(Va(intRef) + (i * 4));
                    if (entry == 0)
                    {
                        break;
                    }

                    var imp = new PeImport { Dll = dll, IatAddress = Va(iatRef) + (i * 4), Delay = true };
                    if ((entry & 0x80000000) != 0)
                    {
                        imp.Ordinal = (ushort)entry;
                    }
                    else
                    {
                        uint hint = Va(entry);
                        imp.Ordinal = mem.Read16(hint);
                        imp.Name = mem.ReadAnsi(hint + 2);
                    }

                    this.DelayImports.Add(imp);
                }
            }
        }
        catch (Exception) { /* malformed table: ignore, it is only informational */ }
    }

    private void ReadImports(Memory mem)
    {
        if (this.dirRva[1] == 0)
        {
            return;
        }

        for (uint d = this.ImageBase + this.dirRva[1]; ; d += 20)
        {
            uint ilt = mem.Read32(d), nameRva = mem.Read32(d + 12), iat = mem.Read32(d + 16);
            if (nameRva == 0 && iat == 0)
            {
                break;
            }

            string dll = mem.ReadAnsi(this.ImageBase + nameRva);
            uint lookup = this.ImageBase + (ilt != 0 ? ilt : iat);
            for (uint i = 0; ; i++)
            {
                uint entry = mem.Read32(lookup + (i * 4));
                if (entry == 0)
                {
                    break;
                }

                var imp = new PeImport { Dll = dll, IatAddress = this.ImageBase + iat + (i * 4) };
                if ((entry & 0x80000000) != 0)
                {
                    imp.Ordinal = (ushort)entry;
                }
                else
                {
                    imp.Ordinal = mem.Read16(this.ImageBase + entry);
                    imp.Name = mem.ReadAnsi(this.ImageBase + entry + 2);
                }

                this.Imports.Add(imp);
            }
        }
    }
}
