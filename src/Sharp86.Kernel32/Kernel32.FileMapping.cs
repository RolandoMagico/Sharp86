using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: file mappings (shared memory).</content>
public static partial class Kernel32
{
    private static readonly List<MappingObject> AllMappings = [];

    private static Dictionary<string, MappingObject> NamedMappings
    {
        get
        {
            if (!E.State.TryGetValue("kernel32.mappings", out var d))
            {
                E.State["kernel32.mappings"] = d = new Dictionary<string, MappingObject>(StringComparer.OrdinalIgnoreCase);
            }

            return (Dictionary<string, MappingObject>)d;
        }
    }

    public static uint CreateFileMappingCore(uint hFile, uint protect, uint sizeHigh, uint sizeLow, string? name)
    {
        if (name != null && NamedMappings.TryGetValue(name, out var existing))
        {
            uint h = E.Handles.Add(existing);
            E.LastError = 183; // ERROR_ALREADY_EXISTS
            return h;
        }

        if (sizeHigh != 0)
        {
            return Fail(ERROR_NOT_ENOUGH_MEMORY);
        }

        var m = new MappingObject { Protect = protect & 0xFF, Name = name };
        m.Writable = m.Protect is 0x04 or 0x40; // PAGE_READWRITE, PAGE_EXECUTE_READWRITE
        if (hFile != 0xFFFFFFFF)
        {
            var f = E.Handles.Get<FileObject>(hFile);
            if (f?.Stream == null)
            {
                return Fail(ERROR_INVALID_HANDLE);
            }

            long len = f.Stream.Length;
            if (sizeLow == 0)
            {
                if (len == 0)
                {
                    return Fail(1006); // ERROR_FILE_INVALID
                }

                sizeLow = (uint)len;
            }
            else if (sizeLow > len)
            {
                if (!m.Writable)
                {
                    return Fail(8); // the file would have to grow
                }

                f.Stream.SetLength(sizeLow);
            }

            m.File = f;
        }
        else if (sizeLow == 0)
        {
            return Fail(ERROR_INVALID_PARAMETER);
        }

        m.Size = sizeLow;
        if (name != null)
        {
            NamedMappings[name] = m;
        }

        AllMappings.Add(m);
        E.LastError = 0;
        return E.Handles.Add(m);
    }

    public static uint MapViewCore(uint hMapping, uint access, uint offset, uint size)
    {
        if (E.Handles.Get(hMapping) is not MappingObject m)
        {
            return Fail(ERROR_INVALID_HANDLE);
        }

        if (offset > m.Size || (size != 0 && (ulong)offset + size > m.Size))
        {
            return Fail(8); // ERROR_NOT_ENOUGH_MEMORY
        }

        if (m.View == 0)
        {
            m.View = E.Space.Allocate(0, m.Size, true, 0x04, AddressSpace.MEM_MAPPED);
            if (m.View == 0)
            {
                return Fail(ERROR_NOT_ENOUGH_MEMORY);
            }

            if (m.File != null)
            {
                if (m.File.Stream is { CanWrite: true } s)
                {
                    s.Flush();
                }

                var buf = new byte[m.Size];
                using var file = OpenMappedFile(m, FileAccess.Read);
                file.ReadAtLeast(buf, buf.Length, false);
                M.Write(m.View, buf);
            }
        }

        m.Views++;
        return m.View + offset;
    }

    public static MappingObject? MappingAt(uint addr) => AllMappings.FirstOrDefault(m => m.View != 0 && addr >= m.View && addr < m.View + m.Size);

    public static void FlushMapping(MappingObject m)
    {
        if (!m.Writable || m.File == null || m.View == 0 || !File.Exists(m.File.HostPath))
        {
            return;
        }

        using var file = OpenMappedFile(m, FileAccess.Write);
        file.Write(M.ReadBytes(m.View, (int)m.Size));
    }

    public static bool UnmapViewCore(uint addr)
    {
        var m = MappingAt(addr);
        if (m == null)
        {
            return FailB(487); // ERROR_INVALID_ADDRESS
        }

        FlushMapping(m);
        if (--m.Views <= 0 && m.File != null)
        {
            E.Space.Release(m.View);
            m.View = 0;
            m.Views = 0;
        }

        return true;
    }

    public static uint OpenFileMappingCore(string name)
    {
        if (!NamedMappings.TryGetValue(name, out var m))
        {
            return Fail(ERROR_FILE_NOT_FOUND);
        }

        return E.Handles.Add(m);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>CreateFileMappingA, CreateFileMappingW: creates a file mapping (of a file, or shared memory for INVALID_HANDLE_VALUE).</summary>
    [ExportAnsiAndWide]
    public static uint CreateFileMapping(uint hFile, uint sa, uint protect, uint sizeHigh, uint sizeLow, uint name, bool wide) => CreateFileMappingCore(hFile, protect, sizeHigh, sizeLow, name == 0 ? null : wide ? U(name) : A(name));

    /// <summary>Writes the changes of a mapped view back to the file.</summary>
    [Export]
    public static bool FlushViewOfFile(uint address, uint size)
    {
        var m = MappingAt(address);
        if (m == null)
        {
            return FailB(487);
        }

        FlushMapping(m);
        return true;
    }

    /// <summary>Maps a view of a file mapping into memory (the file content is copied in).</summary>
    [Export]
    public static uint MapViewOfFile(uint hMapping, uint access, uint offsetHigh, uint offsetLow, uint size) => MapViewCore(hMapping, access, offsetLow, size);

    /// <summary>Maps a view of a file mapping (the requested base address is not honoured).</summary>
    [Export]
    public static uint MapViewOfFileEx(uint hMapping, uint access, uint offsetHigh, uint offsetLow, uint size, uint baseAddress) => MapViewCore(hMapping, access, offsetLow, size);

    /// <summary>OpenFileMappingA, OpenFileMappingW: opens a named file mapping.</summary>
    [ExportAnsiAndWide]
    public static uint OpenFileMapping(uint access, bool inherit, uint name, bool wide) => OpenFileMappingCore(wide ? U(name) : A(name));

    /// <summary>Unmaps a view; changes of a writable view are written back to the file.</summary>
    [Export]
    public static bool UnmapViewOfFile(uint address) => UnmapViewCore(address);

    // ------------------------------------------------------------------ private helpers

    /// <summary>Opens the file of a mapping: the program may have closed its own handle long ago.</summary>
    private static FileStream OpenMappedFile(MappingObject m, FileAccess access) => new(m.File!.HostPath, FileMode.Open, access, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// A file mapping. The whole mapping lives in one guest memory block that is filled from the file when the
    /// first view is mapped and written back on FlushViewOfFile/UnmapViewOfFile (if the view is writable).
    /// Mappings without a file (INVALID_HANDLE_VALUE) are shared memory and keep their block.
    /// </summary>
    public sealed class MappingObject
    {
        public FileObject? File;
        public uint Size;
        public uint Protect;
        public uint View;
        public int Views;
        public bool Writable;
        public string? Name;
    }
}
