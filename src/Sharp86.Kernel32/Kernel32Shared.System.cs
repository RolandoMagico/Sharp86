using Sharp86.Core;
using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Kernel32;

/// <summary>File mappings, atoms, Toolhelp snapshots and resource enumeration.</summary>
public static partial class Kernel32Shared
{
    // ------------------------------------------------------------------ file mappings

    /// <summary>
    /// A file mapping. The whole mapping lives in one guest memory block that is filled from the file when the
    /// first view is mapped and written back on FlushViewOfFile/UnmapViewOfFile (if the view is writable).
    /// Mappings without a file (INVALID_HANDLE_VALUE) are shared memory and keep their block.
    /// </summary>
    public sealed class MappingObject
    {
        public FileObject? File;
        public uint Size, Protect, View;
        public int Views;
        public bool Writable;
        public string? Name;
    }

    static Dictionary<string, MappingObject> NamedMappings
    {
        get
        {
            if (!E.State.TryGetValue("kernel32.mappings", out var d)) E.State["kernel32.mappings"] = d = new Dictionary<string, MappingObject>(StringComparer.OrdinalIgnoreCase);
            return (Dictionary<string, MappingObject>)d;
        }
    }

    static readonly List<MappingObject> AllMappings = [];

    public static uint CreateFileMappingCore(uint hFile, uint protect, uint sizeHigh, uint sizeLow, string? name)
    {
        if (name != null && NamedMappings.TryGetValue(name, out var existing))
        {
            uint h = E.Handles.Add(existing);
            E.LastError = 183; // ERROR_ALREADY_EXISTS
            return h;
        }
        if (sizeHigh != 0) return Fail(ERROR_NOT_ENOUGH_MEMORY);
        var m = new MappingObject { Protect = protect & 0xFF, Name = name };
        m.Writable = m.Protect is 0x04 or 0x40; // PAGE_READWRITE, PAGE_EXECUTE_READWRITE
        if (hFile != 0xFFFFFFFF)
        {
            var f = E.Handles.Get<FileObject>(hFile);
            if (f?.Stream == null) return Fail(ERROR_INVALID_HANDLE);
            long len = f.Stream.Length;
            if (sizeLow == 0)
            {
                if (len == 0) return Fail(1006); // ERROR_FILE_INVALID
                sizeLow = (uint)len;
            }
            else if (sizeLow > len)
            {
                if (!m.Writable) return Fail(8); // the file would have to grow
                f.Stream.SetLength(sizeLow);
            }
            m.File = f;
        }
        else if (sizeLow == 0) return Fail(ERROR_INVALID_PARAMETER);
        m.Size = sizeLow;
        if (name != null) NamedMappings[name] = m;
        AllMappings.Add(m);
        E.LastError = 0;
        return E.Handles.Add(m);
    }

    public static uint MapViewCore(uint hMapping, uint access, uint offset, uint size)
    {
        if (E.Handles.Get(hMapping) is not MappingObject m) return Fail(ERROR_INVALID_HANDLE);
        if (offset > m.Size || (size != 0 && (ulong)offset + size > m.Size)) return Fail(8); // ERROR_NOT_ENOUGH_MEMORY
        if (m.View == 0)
        {
            m.View = E.Space.Allocate(0, m.Size, true, 0x04);
            if (m.View == 0) return Fail(ERROR_NOT_ENOUGH_MEMORY);
            if (m.File?.Stream is { } s)
            {
                var buf = new byte[m.Size];
                long pos = s.Position;
                s.Position = 0;
                int read = 0;
                while (read < buf.Length) { int n = s.Read(buf, read, buf.Length - read); if (n <= 0) break; read += n; }
                s.Position = pos;
                M.Write(m.View, buf);
            }
        }
        m.Views++;
        return m.View + offset;
    }

    public static MappingObject? MappingAt(uint addr) => AllMappings.FirstOrDefault(m => m.View != 0 && addr >= m.View && addr < m.View + m.Size);

    public static void FlushMapping(MappingObject m)
    {
        if (!m.Writable || m.File?.Stream is not { } s || m.View == 0) return;
        long pos = s.Position;
        s.Position = 0;
        s.Write(M.ReadBytes(m.View, (int)m.Size));
        s.Flush();
        s.Position = pos;
    }

    public static bool UnmapViewCore(uint addr)
    {
        var m = MappingAt(addr);
        if (m == null) return FailB(487); // ERROR_INVALID_ADDRESS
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
        if (!NamedMappings.TryGetValue(name, out var m)) return Fail(ERROR_FILE_NOT_FOUND);
        return E.Handles.Add(m);
    }

    // ------------------------------------------------------------------ atoms

    public sealed class AtomTable
    {
        public readonly Dictionary<ushort, (string name, int refs)> Atoms = new();
        public ushort Next = 0xC000;

        public ushort Add(string name)
        {
            if (name.StartsWith('#') && ushort.TryParse(name.AsSpan(1), out ushort id) && id is > 0 and < 0xC000) return id;
            foreach (var (a, e) in Atoms)
                if (string.Equals(e.name, name, StringComparison.OrdinalIgnoreCase)) { Atoms[a] = (e.name, e.refs + 1); return a; }
            ushort atom = Next++;
            Atoms[atom] = (name, 1);
            return atom;
        }

        public ushort Find(string name)
        {
            if (name.StartsWith('#') && ushort.TryParse(name.AsSpan(1), out ushort id) && id is > 0 and < 0xC000) return id;
            foreach (var (a, e) in Atoms) if (string.Equals(e.name, name, StringComparison.OrdinalIgnoreCase)) return a;
            return 0;
        }

        public string? Name(ushort atom) => atom < 0xC000 ? (atom == 0 ? null : "#" + atom) : Atoms.TryGetValue(atom, out var e) ? e.name : null;

        public bool Delete(ushort atom)
        {
            if (atom < 0xC000) return atom != 0;
            if (!Atoms.TryGetValue(atom, out var e)) return false;
            if (e.refs <= 1) Atoms.Remove(atom); else Atoms[atom] = (e.name, e.refs - 1);
            return true;
        }
    }

    public static AtomTable Atoms(bool global)
    {
        string key = global ? "kernel32.globalatoms" : "kernel32.localatoms";
        if (!E.State.TryGetValue(key, out var t)) E.State[key] = t = new AtomTable();
        return (AtomTable)t;
    }

    /// <summary>Reads an atom name argument: MAKEINTATOM (value below 0x10000) or a string.</summary>
    public static string AtomArg(uint p, bool wide) => (p >> 16) == 0 ? "#" + (p & 0xFFFF) : wide ? U(p) : A(p);

    public static ushort AddAtomCore(uint p, bool wide, bool global)
    {
        string name = AtomArg(p, wide);
        if (name.Length == 0 || name.Length > 255) { E.LastError = ERROR_INVALID_PARAMETER; return 0; }
        return Atoms(global).Add(name);
    }

    public static uint GetAtomNameCore(uint atom, uint buf, int size, bool wide, bool global)
    {
        string? n = Atoms(global).Name((ushort)atom);
        if (n == null || size <= 0) return Fail(ERROR_INVALID_HANDLE);
        if (n.Length > size - 1) n = n[..(size - 1)];
        if (wide) M.WriteUtf16(buf, n); else E.WriteAnsiString(buf, n);
        return (uint)n.Length;
    }

    // ------------------------------------------------------------------ Toolhelp snapshots

    public sealed class Snapshot
    {
        public readonly List<(uint pid, uint parent, string exe, int threads)> Processes = [];
        public readonly List<(string name, string path, uint baseAddr, uint size)> Modules = [];
        public readonly List<(uint tid, uint pid)> Threads = [];
        public int ProcessIndex, ModuleIndex, ThreadIndex;
    }

    public const uint TH32CS_SNAPPROCESS = 0x2, TH32CS_SNAPTHREAD = 0x4, TH32CS_SNAPMODULE = 0x8, TH32CS_SNAPMODULE32 = 0x10;

    /// <summary>A snapshot of the "system": idle process, System, explorer.exe and this program with its modules.</summary>
    public static uint CreateSnapshotCore(uint flags, uint pid)
    {
        var s = new Snapshot();
        const uint Explorer = 0x7A0;
        if ((flags & TH32CS_SNAPPROCESS) != 0)
        {
            s.Processes.Add((0, 0, "[System Process]", 1));
            s.Processes.Add((4, 0, "System", 1));
            s.Processes.Add((Explorer, 0, "explorer.exe", 1));
            s.Processes.Add((E.ProcessId, Explorer, Path.GetFileName(E.MainModule.HostPath), 1));
        }
        if ((flags & TH32CS_SNAPTHREAD) != 0) s.Threads.Add((E.ThreadId, E.ProcessId));
        if ((flags & (TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32)) != 0 && (pid == 0 || pid == E.ProcessId))
            foreach (var m in E.Modules)
            {
                string path = m.Image != null ? E.Paths.ToWin(m.HostPath) : @"C:\windows\system32\" + m.Name.ToLowerInvariant();
                s.Modules.Add((m.Name, path, m.Base, m.Image?.SizeOfImage ?? 0x10000));
            }
        return E.Handles.Add(s);
    }

    /// <summary>Fills a PROCESSENTRY32(W) with the next process.</summary>
    public static bool NextProcess(uint h, uint pe, bool first, bool wide)
    {
        if (E.Handles.Get(h) is not Snapshot s) return FailB(ERROR_INVALID_HANDLE);
        if (first) s.ProcessIndex = 0;
        if (s.ProcessIndex >= s.Processes.Count) return FailB(ERROR_NO_MORE_FILES);
        var (pid, parent, exe, threads) = s.Processes[s.ProcessIndex++];
        uint size = M.Read32(pe);
        // dwSize, cntUsage, th32ProcessID, th32DefaultHeapID, th32ModuleID, cntThreads, th32ParentProcessID, pcPriClassBase, dwFlags, szExeFile[260]
        M.Fill(pe + 4, 0, Math.Min(size, wide ? 556u : 296u) - 4);
        M.Write32(pe + 8, pid);
        M.Write32(pe + 20, (uint)threads);
        M.Write32(pe + 24, parent);
        M.Write32(pe + 28, 8);
        if (wide) M.WriteUtf16(pe + 36, exe); else E.WriteAnsiString(pe + 36, exe);
        return true;
    }

    /// <summary>Fills a MODULEENTRY32(W) with the next module.</summary>
    public static bool NextModule(uint h, uint me, bool first, bool wide)
    {
        if (E.Handles.Get(h) is not Snapshot s) return FailB(ERROR_INVALID_HANDLE);
        if (first) s.ModuleIndex = 0;
        if (s.ModuleIndex >= s.Modules.Count) return FailB(ERROR_NO_MORE_FILES);
        var (name, path, baseAddr, size) = s.Modules[s.ModuleIndex++];
        uint cs = wide ? 2u : 1u;
        // dwSize, th32ModuleID, th32ProcessID, GlblcntUsage, ProccntUsage, modBaseAddr, modBaseSize, hModule, szModule[256], szExePath[260]
        M.Fill(me + 4, 0, Math.Min(M.Read32(me), wide ? 1064u : 548u) - 4);
        M.Write32(me + 4, 1);
        M.Write32(me + 8, E.ProcessId);
        M.Write32(me + 12, 0xFFFF);
        M.Write32(me + 16, 0xFFFF);
        M.Write32(me + 20, baseAddr);
        M.Write32(me + 24, size);
        M.Write32(me + 28, baseAddr);
        if (wide) { M.WriteUtf16(me + 32, name); M.WriteUtf16(me + 32 + 256 * cs, path); }
        else { E.WriteAnsiString(me + 32, name); E.WriteAnsiString(me + 32 + 256, path); }
        return true;
    }

    /// <summary>Fills a THREADENTRY32 with the next thread.</summary>
    public static bool NextThread(uint h, uint te, bool first)
    {
        if (E.Handles.Get(h) is not Snapshot s) return FailB(ERROR_INVALID_HANDLE);
        if (first) s.ThreadIndex = 0;
        if (s.ThreadIndex >= s.Threads.Count) return FailB(ERROR_NO_MORE_FILES);
        var (tid, pid) = s.Threads[s.ThreadIndex++];
        // dwSize, cntUsage, th32ThreadID, th32OwnerProcessID, tpBasePri, tpDeltaPri, dwFlags
        M.Fill(te + 4, 0, 24);
        M.Write32(te + 8, tid);
        M.Write32(te + 12, pid);
        M.Write32(te + 16, 8);
        return true;
    }

    // ------------------------------------------------------------------ resource enumeration

    /// <summary>Passes a resource type or name to a callback as Windows does: an ID as MAKEINTRESOURCE, a string as a temporary copy.</summary>
    public static uint ResArg(ResId id, bool wide, List<uint> temps)
    {
        if (id.IsId) return id.Id;
        uint p = wide ? E.AllocUtf16(id.Name!) : E.ProcessHeap.Alloc((uint)id.Name!.Length + 1);
        if (!wide) E.WriteAnsiString(p, id.Name!);
        temps.Add(p);
        return p;
    }
}
