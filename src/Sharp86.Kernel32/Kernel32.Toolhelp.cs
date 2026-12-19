using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: toolhelp snapshots.</content>
public static partial class Kernel32
{
    public const uint TH32CS_SNAPPROCESS = 0x2;
    public const uint TH32CS_SNAPTHREAD = 0x4;
    public const uint TH32CS_SNAPMODULE = 0x8;
    public const uint TH32CS_SNAPMODULE32 = 0x10;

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

        if ((flags & TH32CS_SNAPTHREAD) != 0)
        {
            s.Threads.Add((E.ThreadId, E.ProcessId));
        }

        if ((flags & (TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32)) != 0 && (pid == 0 || pid == E.ProcessId))
        {
            foreach (var m in E.Modules)
            {
                string path = m.Image != null ? E.Paths.ToWin(m.HostPath) : @"C:\windows\system32\" + m.Name.ToLowerInvariant();
                s.Modules.Add((m.Name, path, m.Base, m.Image?.SizeOfImage ?? 0x10000));
            }
        }

        return E.Handles.Add(s);
    }

    /// <summary>Fills a PROCESSENTRY32(W) with the next process.</summary>
    public static bool NextProcess(uint h, uint pe, bool first, bool wide)
    {
        if (E.Handles.Get(h) is not Snapshot s)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (first)
        {
            s.ProcessIndex = 0;
        }

        if (s.ProcessIndex >= s.Processes.Count)
        {
            return FailB(ERROR_NO_MORE_FILES);
        }

        var (pid, parent, exe, threads) = s.Processes[s.ProcessIndex++];
        uint size = M.Read32(pe);

        // dwSize, cntUsage, th32ProcessID, th32DefaultHeapID, th32ModuleID, cntThreads, th32ParentProcessID, pcPriClassBase, dwFlags, szExeFile[260]
        M.Fill(pe + 4, 0, Math.Min(size, wide ? 556u : 296u) - 4);
        M.Write32(pe + 8, pid);
        M.Write32(pe + 20, (uint)threads);
        M.Write32(pe + 24, parent);
        M.Write32(pe + 28, 8);
        if (wide)
        {
            M.WriteUtf16(pe + 36, exe);
        }
        else
        {
            E.WriteAnsiString(pe + 36, exe);
        }

        return true;
    }

    /// <summary>Fills a MODULEENTRY32(W) with the next module.</summary>
    public static bool NextModule(uint h, uint me, bool first, bool wide)
    {
        if (E.Handles.Get(h) is not Snapshot s)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (first)
        {
            s.ModuleIndex = 0;
        }

        if (s.ModuleIndex >= s.Modules.Count)
        {
            return FailB(ERROR_NO_MORE_FILES);
        }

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
        if (wide)
        {
            M.WriteUtf16(me + 32, name);
            M.WriteUtf16(me + 32 + (256 * cs), path);
        }
        else
        {
            E.WriteAnsiString(me + 32, name);
            E.WriteAnsiString(me + 32 + 256, path);
        }

        return true;
    }

    /// <summary>Fills a THREADENTRY32 with the next thread.</summary>
    public static bool NextThread(uint h, uint te, bool first)
    {
        if (E.Handles.Get(h) is not Snapshot s)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (first)
        {
            s.ThreadIndex = 0;
        }

        if (s.ThreadIndex >= s.Threads.Count)
        {
            return FailB(ERROR_NO_MORE_FILES);
        }

        var (tid, pid) = s.Threads[s.ThreadIndex++];

        // dwSize, cntUsage, th32ThreadID, th32OwnerProcessID, tpBasePri, tpDeltaPri, dwFlags
        M.Fill(te + 4, 0, 24);
        M.Write32(te + 8, tid);
        M.Write32(te + 12, pid);
        M.Write32(te + 16, 8);
        return true;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Takes a snapshot of processes, threads and modules (this program, explorer.exe and System).</summary>
    [Export]
    public static uint CreateToolhelp32Snapshot(uint flags, uint pid) => CreateSnapshotCore(flags, pid);

    /// <summary>Returns the first module of a snapshot.</summary>
    [Export]
    public static bool Module32First(uint h, uint me) => NextModule(h, me, true, false);

    /// <summary>Returns the first module of a snapshot.</summary>
    [Export]
    public static bool Module32FirstW(uint h, uint me) => NextModule(h, me, true, true);

    /// <summary>Returns the next module of a snapshot.</summary>
    [Export]
    public static bool Module32Next(uint h, uint me) => NextModule(h, me, false, false);

    /// <summary>Returns the next module of a snapshot.</summary>
    [Export]
    public static bool Module32NextW(uint h, uint me) => NextModule(h, me, false, true);

    /// <summary>Returns the first process of a snapshot.</summary>
    [Export]
    public static bool Process32First(uint h, uint pe) => NextProcess(h, pe, true, false);

    /// <summary>Returns the first process of a snapshot.</summary>
    [Export]
    public static bool Process32FirstW(uint h, uint pe) => NextProcess(h, pe, true, true);

    /// <summary>Returns the next process of a snapshot.</summary>
    [Export]
    public static bool Process32Next(uint h, uint pe) => NextProcess(h, pe, false, false);

    /// <summary>Returns the next process of a snapshot.</summary>
    [Export]
    public static bool Process32NextW(uint h, uint pe) => NextProcess(h, pe, false, true);

    /// <summary>Returns the first thread of a snapshot.</summary>
    [Export]
    public static bool Thread32First(uint h, uint te) => NextThread(h, te, true);

    /// <summary>Returns the next thread of a snapshot.</summary>
    [Export]
    public static bool Thread32Next(uint h, uint te) => NextThread(h, te, false);

    public sealed class Snapshot
    {
        public readonly List<(uint pid, uint parent, string exe, int threads)> Processes = [];
        public readonly List<(string name, string path, uint baseAddr, uint size)> Modules = [];
        public readonly List<(uint tid, uint pid)> Threads = [];
        public int ProcessIndex;
        public int ModuleIndex;
        public int ThreadIndex;
    }
}
