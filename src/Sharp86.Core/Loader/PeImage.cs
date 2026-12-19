using System.Buffers.Binary;
using System.Text;
using Sharp86.Core;

namespace Sharp86.Loader;

public sealed class PeImport
{
    public required string Dll;
    public string? Name;       // null => import by ordinal
    public ushort Ordinal;
    public uint IatAddress;    // absolute address of the IAT entry
    /// <summary>True for delay-load imports: resolved at the first call by the program's own helper (LoadLibrary + GetProcAddress).</summary>
    public bool Delay;
    public override string ToString() => Name != null ? $"{Dll}!{Name}" : $"{Dll}!#{Ordinal}";
}

public sealed class PeSection
{
    public required string Name;
    public uint VirtualAddress;
    public uint VirtualSize;
    public uint RawOffset;
    public uint RawSize;
    public uint Characteristics;
}

/// <summary>Reads a PE32 file (Windows x86) and maps it into the emulated address space.</summary>
public sealed class PeImage
{
    public uint ImageBase { get; private set; }
    public uint PreferredBase { get; private set; }
    public uint SizeOfImage { get; private set; }
    public uint EntryPointRva { get; private set; }
    public ushort Subsystem { get; private set; }
    public ushort Characteristics { get; private set; }
    public uint StackReserve { get; private set; }
    public uint StackCommit { get; private set; }
    public List<PeSection> Sections { get; } = [];
    public List<PeImport> Imports { get; } = [];
    /// <summary>Delay-load imports (IMAGE_DIRECTORY_ENTRY_DELAY_IMPORT); informational only.</summary>
    public List<PeImport> DelayImports { get; } = [];
    public uint TlsDirRva { get; private set; }
    public uint ExportDirRva { get; private set; }
    public bool IsDll => (Characteristics & 0x2000) != 0;

    readonly byte[] _file;
    readonly uint[] _dirRva = new uint[16];
    readonly uint[] _dirSize = new uint[16];
    uint _sizeOfHeaders;

    public PeImage(byte[] file)
    {
        _file = file;
        if (file.Length < 0x40 || file[0] != 'M' || file[1] != 'Z')
        {
            throw new BadImageFormatException("No MZ signature – not a Windows EXE.");
        }

        int pe = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(0x3C));
        if (pe <= 0 || pe + 24 > file.Length || BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(pe)) != 0x00004550)
        {
            throw new BadImageFormatException("No PE signature (possibly a plain DOS program).");
        }

        ushort machine = U16(pe + 4);
        if (machine == 0x8664)
        {
            throw new BadImageFormatException("This is a 64-bit EXE (x64). Only 32-bit x86 programs are supported.");
        }

        if (machine != 0x014C)
        {
            throw new BadImageFormatException($"Unsupported architecture 0x{machine:X4} (expected i386 = 0x014C).");
        }

        int nSections = U16(pe + 6);
        int optSize = U16(pe + 20);
        Characteristics = U16(pe + 22);
        int opt = pe + 24;
        if (U16(opt) != 0x10B)
        {
            throw new BadImageFormatException("Optional header is not PE32.");
        }

        EntryPointRva = U32(opt + 16);
        PreferredBase = ImageBase = U32(opt + 28);
        SizeOfImage = U32(opt + 56);
        _sizeOfHeaders = U32(opt + 60);
        Subsystem = U16(opt + 68);
        StackReserve = U32(opt + 72);
        StackCommit = U32(opt + 76);
        uint nDirs = Math.Min(U32(opt + 92), 16);
        for (int i = 0; i < nDirs; i++)
        {
            _dirRva[i] = U32(opt + 96 + i * 8);
            _dirSize[i] = U32(opt + 100 + i * 8);
        }
        ExportDirRva = _dirRva[0];
        TlsDirRva = _dirRva[9];

        int sec = opt + optSize;
        for (int i = 0; i < nSections; i++, sec += 40)
        {
            var name = Encoding.ASCII.GetString(_file, sec, 8).TrimEnd('\0');
            Sections.Add(new PeSection
            {
                Name = name,
                VirtualSize = U32(sec + 8),
                VirtualAddress = U32(sec + 12),
                RawSize = U32(sec + 16),
                RawOffset = U32(sec + 20),
                Characteristics = U32(sec + 36),
            });
        }
    }

    ushort U16(int off) => BinaryPrimitives.ReadUInt16LittleEndian(_file.AsSpan(off));
    uint U32(int off) => BinaryPrimitives.ReadUInt32LittleEndian(_file.AsSpan(off));

    /// <summary>Maps headers and sections, relocates if necessary and collects the imports.</summary>
    public void Map(AddressSpace space, string name)
    {
        uint size = AddressSpace.AlignUp(SizeOfImage, Memory.PageSize);
        uint b = space.Allocate(PreferredBase, size, true, 0x40, AddressSpace.MEM_IMAGE, name);
        if (b == 0)
        {
            if (_dirRva[5] == 0 || (Characteristics & 0x0001) != 0)
            {
                throw new BadImageFormatException($"Image cannot be loaded at 0x{PreferredBase:X8} and has no relocations.");
            }

            b = space.Allocate(0, size, true, 0x40, AddressSpace.MEM_IMAGE, name);
        }
        ImageBase = b;
        var mem = space.Mem;
        mem.Write(b, _file.AsSpan(0, (int)Math.Min(_sizeOfHeaders, (uint)_file.Length)));
        foreach (var s in Sections)
        {
            uint n = s.VirtualSize == 0 ? s.RawSize : Math.Min(s.RawSize, s.VirtualSize);
            if (s.RawOffset != 0 && n > 0 && s.RawOffset < _file.Length)
            {
                mem.Write(b + s.VirtualAddress, _file.AsSpan((int)s.RawOffset, (int)Math.Min(n, (uint)_file.Length - s.RawOffset)));
            }
        }
        if (ImageBase != PreferredBase)
        {
            ApplyRelocations(mem, ImageBase - PreferredBase);
        }

        ReadImports(mem);
        ReadDelayImports(mem);
    }

    void ApplyRelocations(Memory mem, uint delta)
    {
        uint p = ImageBase + _dirRva[5], end = p + _dirSize[5];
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
                uint addr = ImageBase + pageRva + (uint)(entry & 0xFFF);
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
    void ReadDelayImports(Memory mem)
    {
        if (_dirRva[13] == 0)
        {
            return;
        }

        try
        {
            for (uint d = ImageBase + _dirRva[13]; ; d += 32)
            {
                uint attrs = mem.Read32(d), nameRef = mem.Read32(d + 4), iatRef = mem.Read32(d + 12), intRef = mem.Read32(d + 16);
                if (nameRef == 0)
                {
                    break;
                }

                uint Va(uint v) => (attrs & 1) != 0 ? ImageBase + v : v;
                string dll = mem.ReadAnsi(Va(nameRef));
                for (uint i = 0; ; i++)
                {
                    uint entry = mem.Read32(Va(intRef) + i * 4);
                    if (entry == 0)
                    {
                        break;
                    }

                    var imp = new PeImport { Dll = dll, IatAddress = Va(iatRef) + i * 4, Delay = true };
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
                    DelayImports.Add(imp);
                }
            }
        }
        catch (Exception) { /* malformed table: ignore, it is only informational */ }
    }

    void ReadImports(Memory mem)
    {
        if (_dirRva[1] == 0)
        {
            return;
        }

        for (uint d = ImageBase + _dirRva[1]; ; d += 20)
        {
            uint ilt = mem.Read32(d), nameRva = mem.Read32(d + 12), iat = mem.Read32(d + 16);
            if (nameRva == 0 && iat == 0)
            {
                break;
            }

            string dll = mem.ReadAnsi(ImageBase + nameRva);
            uint lookup = ImageBase + (ilt != 0 ? ilt : iat);
            for (uint i = 0; ; i++)
            {
                uint entry = mem.Read32(lookup + i * 4);
                if (entry == 0)
                {
                    break;
                }

                var imp = new PeImport { Dll = dll, IatAddress = ImageBase + iat + i * 4 };
                if ((entry & 0x80000000) != 0)
                {
                    imp.Ordinal = (ushort)entry;
                }
                else
                {
                    imp.Ordinal = mem.Read16(ImageBase + entry);
                    imp.Name = mem.ReadAnsi(ImageBase + entry + 2);
                }
                Imports.Add(imp);
            }
        }
    }
}
