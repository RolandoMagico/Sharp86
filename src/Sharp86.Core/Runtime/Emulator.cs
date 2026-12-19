using System.Text;
using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Loader;

namespace Sharp86.Runtime;

public sealed class EmulatorOptions
{
    public required string ExePath;
    public string[] Args = [];
    public bool Trace;
    /// <summary>Assemblies containing the DLL classes (Kernel32, Msvcrt, …).</summary>
    public IReadOnlyList<System.Reflection.Assembly> ApiAssemblies = [];
    public bool NoGui;
    /// <summary>Windows version reported to the program (GetVersion, GetVersionEx, PEB).</summary>
    public (int Major, int Minor, int Build) WindowsVersion = (10, 0, 19045);
    /// <summary>Language and region reported to the program (GetSystemDefaultLCID, GetLocaleInfo, …).</summary>
    public LocaleData Locale = Locales.EnUs;
    /// <summary>Compile hot x86 code to native code (dynamic recompiler); false = interpreter only.</summary>
    public bool Jit = true;
    /// <summary>Backend for audio (and later display/input). Default: <see cref="Sharp86.Host.HeadlessHost"/>.</summary>
    public Sharp86.Host.IHost? Host;
    public string? CDrive;
    /// <summary>Saves the main window as a BMP file when the program first waits for input (--screenshot).</summary>
    public string? ScreenshotPath;
    /// <summary>Closes the main window (WM_CLOSE) this many milliseconds after it was created; 0 = never (--close-after).</summary>
    public uint CloseAfterMs;
    public TextWriter Log = Console.Error;
}

public sealed class ProcessExitException(int code) : Exception($"ExitProcess({code})")
{
    public int Code { get; } = code;
}

public sealed class UnhandledGuestException(string message, uint code) : Exception(message)
{
    public uint Code { get; } = code;
}

/// <summary>A loaded module: either a real PE DLL/EXE or a built-in (.NET) DLL.</summary>
public sealed class Module
{
    public required string Name;         // e.g. "KERNEL32.dll"
    public uint Base;
    public PeImage? Image;               // null = built-in (implemented in .NET)
    public string HostPath = "";
    public Dictionary<string, uint> Exports = new(StringComparer.Ordinal);
    public Dictionary<ushort, uint> OrdinalExports = new();
    public Dictionary<string, string> Forwarders = new(StringComparer.Ordinal);
    public bool Initialized;
}

/// <summary>The emulated Windows process.</summary>
public sealed class Emulator
{
    public EmulatorOptions Options { get; }
    public Memory Mem { get; } = new();
    public AddressSpace Space { get; }
    public X86Cpu Cpu { get; }
    public ApiRegistry Api { get; }
    public Sharp86.Host.IHost Host { get; }
    public AsyncScheduler Async { get; }
    public ComRegistry Com { get; }
    public HandleTable Handles { get; } = new();
    public ConsoleIO Console { get; } = new();
    public PathMapper Paths { get; }
    public Heap ProcessHeap { get; }
    public uint ProcessHeapHandle { get; }
    public Dictionary<uint, Heap> Heaps { get; } = new();
    public Dictionary<string, object> State { get; } = new(); // free-form storage for API implementations

    public uint TebAddr { get; private set; }
    public uint PebAddr { get; private set; }
    public uint StackTop { get; private set; }
    public uint StackLimit { get; private set; }
    public Module MainModule { get; private set; } = null!;
    public List<Module> Modules { get; } = [];
    public string ExeWinPath { get; private set; } = "";
    public string CommandLine { get; private set; } = "";
    public uint StdIn;
    public uint StdOut;
    public uint StdErr;
    public uint TopLevelFilter;
    public int ExitCode;
    public readonly uint ProcessId = 0x1000 + (uint)System.Environment.ProcessId % 0x1000 * 4;
    public readonly uint ThreadId = 0x2004;
    public SortedDictionary<string, string> Environment { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<uint> AtExit { get; } = [];

    readonly List<(uint low, uint high)> _frames = [];

    public Emulator(EmulatorOptions options)
    {
        Options = options;
        Sharp86.Api.W.E = this;
        System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Space = new AddressSpace(Mem);
        Cpu = new X86Cpu(Mem);
        if (options.Jit && System.Environment.GetEnvironmentVariable("SHARP86_JIT") != "0")
        {
            Cpu.Jit = new Sharp86.Cpu.Jit.BlockJit(Cpu);
        }

        Api = new ApiRegistry(this, options.ApiAssemblies) { Trace = options.Trace };
        Host = options.Host ?? new Sharp86.Host.HeadlessHost();
        Async = new AsyncScheduler(this);
        Com = new ComRegistry(this);
        Paths = new PathMapper(options.CDrive ?? Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".sharp86", "drive_c"));
        // Map the thunk range (filled with INT3) so that reads of function addresses do not crash
        Mem.Map(ApiRegistry.ThunkBase, 0x100000);
        Mem.Fill(ApiRegistry.ThunkBase, 0xCC, 0x100000);
        ProcessHeapHandle = Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "heap-handle");
        ProcessHeap = new Heap(Space, "process");
        Heaps[ProcessHeapHandle] = ProcessHeap;
        StdIn = Handles.Add(new FileObject { Console = ConsoleKind.In });
        StdOut = Handles.Add(new FileObject { Console = ConsoleKind.Out });
        StdErr = Handles.Add(new FileObject { Console = ConsoleKind.Err });
    }

    static readonly long StartTicks = System.Environment.TickCount64;

    /// <summary>Milliseconds "since boot" as reported by GetTickCount/timeGetTime (starts at one hour).</summary>
    public uint TickCount => (uint)(System.Environment.TickCount64 - StartTicks + 3_600_000);

    public void Log(string s)
    {
        Console.Flush();
        Options.Log.WriteLine(s);
    }

    public uint LastError
    {
        get => Mem.Read32(TebAddr + 0x34);
        set => Mem.Write32(TebAddr + 0x34, value);
    }

    // ------------------------------------------------------------------ Loading

    public void Load()
    {
        string exe = Path.GetFullPath(Options.ExePath);
        var image = new PeImage(File.ReadAllBytes(exe));
        if (image.IsDll)
        {
            throw new BadImageFormatException("The file is a DLL, not an EXE.");
        }

        image.Map(Space, Path.GetFileName(exe));
        MainModule = new Module { Name = Path.GetFileName(exe), Base = image.ImageBase, Image = image, HostPath = exe };
        ReadExports(MainModule);
        Modules.Add(MainModule);
        ExeWinPath = Paths.ToWin(exe);

        var argv = new List<string> { ExeWinPath };
        argv.AddRange(Options.Args);
        CommandLine = string.Join(' ', argv.Select(QuoteArg));

        foreach (System.Collections.DictionaryEntry kv in System.Environment.GetEnvironmentVariables())
        {
            string k = (string)kv.Key;
            if (k is "PATH" or "PWD" or "OLDPWD" or "_" || k.StartsWith("DYLD_"))
            {
                continue;
            }

            Environment[k] = (string)kv.Value!;
        }
        Environment["PATH"] = @"C:\windows\system32;C:\windows";
        Environment["OS"] = "Windows_NT";
        Environment["SystemRoot"] = @"C:\windows";
        Environment["windir"] = @"C:\windows";
        Environment["SystemDrive"] = "C:";
        Environment["TEMP"] = Environment["TMP"] = @"C:\windows\temp";
        Environment["USERNAME"] = System.Environment.UserName;
        Environment["COMPUTERNAME"] = System.Environment.MachineName.ToUpperInvariant();
        Environment["USERPROFILE"] = Paths.ToWin(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile));
        Environment["PROCESSOR_ARCHITECTURE"] = "x86";
        Environment["NUMBER_OF_PROCESSORS"] = "1";

        SetupThreadAndProcessBlocks(image);
        ResolveImports(MainModule);
        SetupTls(image);
    }

    static string QuoteArg(string a) => a.Length > 0 && !a.Any(c => c == ' ' || c == '\t' || c == '"') ? a : "\"" + a.Replace("\"", "\\\"") + "\"";

    void SetupThreadAndProcessBlocks(PeImage image)
    {
        uint stackSize = Math.Clamp(image.StackReserve, 0x100000u, 0x4000000u);
        uint stack = Space.Allocate(0, stackSize, true, 0x04, AddressSpace.MEM_PRIVATE, "stack");
        StackLimit = stack;
        StackTop = stack + stackSize;
        Cpu.R[X86Cpu.ESP] = StackTop - 16;
        Cpu.R[X86Cpu.EBP] = 0;

        TebAddr = Space.Allocate(0x7FFDE000, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "TEB");
        if (TebAddr == 0)
        {
            TebAddr = Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "TEB");
        }

        PebAddr = Space.Allocate(0x7FFDF000, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "PEB");
        if (PebAddr == 0)
        {
            PebAddr = Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "PEB");
        }

        Cpu.FsBase = TebAddr;

        Mem.Write32(TebAddr + 0x00, 0xFFFFFFFF);    // SEH chain empty
        Mem.Write32(TebAddr + 0x04, StackTop);
        Mem.Write32(TebAddr + 0x08, StackLimit);
        Mem.Write32(TebAddr + 0x18, TebAddr);       // Self
        Mem.Write32(TebAddr + 0x20, ProcessId);
        Mem.Write32(TebAddr + 0x24, ThreadId);
        Mem.Write32(TebAddr + 0x30, PebAddr);

        Mem.Write32(PebAddr + 0x08, image.ImageBase);
        uint ldr = PebAddr + 0x800;
        Mem.Write32(ldr, 0x30);
        Mem.Write8(ldr + 4, 1);
        for (uint o = 0x0C; o <= 0x1C; o += 8)
        {
            Mem.Write32(ldr + o, ldr + o);
            Mem.Write32(ldr + o + 4, ldr + o);
        }
        Mem.Write32(PebAddr + 0x0C, ldr);
        // RTL_USER_PROCESS_PARAMETERS with ImagePathName and CommandLine
        uint pp = ProcessHeap.Alloc(0x300, true);
        uint img = ProcessHeap.Alloc((uint)(ExeWinPath.Length + 1) * 2);
        Mem.WriteUtf16(img, ExeWinPath);
        uint cmd = ProcessHeap.Alloc((uint)(CommandLine.Length + 1) * 2);
        Mem.WriteUtf16(cmd, CommandLine);
        Mem.Write32(pp, 0x300);
        Mem.Write32(pp + 8, 1);
        Mem.Write16(pp + 0x38, (ushort)(ExeWinPath.Length * 2));
        Mem.Write16(pp + 0x3A, (ushort)(ExeWinPath.Length * 2 + 2));
        Mem.Write32(pp + 0x3C, img);
        Mem.Write16(pp + 0x40, (ushort)(CommandLine.Length * 2));
        Mem.Write16(pp + 0x42, (ushort)(CommandLine.Length * 2 + 2));
        Mem.Write32(pp + 0x44, cmd);
        Mem.Write32(PebAddr + 0x10, pp);
        Mem.Write32(PebAddr + 0x18, ProcessHeapHandle);
        Mem.Write32(PebAddr + 0x64, 1);             // NumberOfProcessors
        var ver = Options.WindowsVersion;
        Mem.Write32(PebAddr + 0xA4, (uint)ver.Major);  // OSMajorVersion (default: Windows 10)
        Mem.Write32(PebAddr + 0xA8, (uint)ver.Minor);
        Mem.Write16(PebAddr + 0xAC, (ushort)ver.Build);
        Mem.Write32(PebAddr + 0xB0, 2);
    }

    void SetupTls(PeImage image)
    {
        if (image.TlsDirRva == 0)
        {
            return;
        }

        uint dir = image.ImageBase + image.TlsDirRva;
        uint start = Mem.Read32(dir), end = Mem.Read32(dir + 4), indexAddr = Mem.Read32(dir + 8);
        uint zeroFill = Mem.Read32(dir + 16);
        uint size = end - start + zeroFill;
        uint block = ProcessHeap.Alloc(Math.Max(size, 4), true);
        if (end > start)
        {
            Mem.Copy(block, start, end - start);
        }

        uint array = ProcessHeap.Alloc(64 * 4, true);
        Mem.Write32(array, block);
        Mem.Write32(TebAddr + 0x2C, array);
        if (indexAddr != 0)
        {
            Mem.Write32(indexAddr, 0);
        }
    }

    IEnumerable<uint> TlsCallbacks(PeImage image)
    {
        if (image.TlsDirRva == 0)
        {
            yield break;
        }

        uint cb = Mem.Read32(image.ImageBase + image.TlsDirRva + 12);
        if (cb == 0)
        {
            yield break;
        }

        for (uint p = cb; ; p += 4)
        {
            uint f = Mem.Read32(p);
            if (f == 0)
            {
                yield break;
            }

            yield return f;
        }
    }

    void ReadExports(Module m)
    {
        var img = m.Image!;
        if (img.ExportDirRva == 0)
        {
            return;
        }

        uint d = m.Base + img.ExportDirRva;
        uint ordBase = Mem.Read32(d + 16), nFuncs = Mem.Read32(d + 20), nNames = Mem.Read32(d + 24);
        uint funcs = m.Base + Mem.Read32(d + 28), names = m.Base + Mem.Read32(d + 32), ords = m.Base + Mem.Read32(d + 36);
        // export directory bounds for forwarders
        uint expStart = img.ExportDirRva;
        uint expEnd = expStart + 0x10000;
        for (uint i = 0; i < nFuncs; i++)
        {
            uint rva = Mem.Read32(funcs + i * 4);
            if (rva == 0)
            {
                continue;
            }

            m.OrdinalExports[(ushort)(ordBase + i)] = m.Base + rva;
        }
        for (uint i = 0; i < nNames; i++)
        {
            string name = Mem.ReadAnsi(m.Base + Mem.Read32(names + i * 4));
            ushort idx = Mem.Read16(ords + i * 2);
            uint rva = Mem.Read32(funcs + idx * 4u);
            if (rva >= expStart && rva < expEnd && Mem.ReadAnsi(m.Base + rva, 128) is var fw && fw.Contains('.') && !fw.Contains(' ') && fw.Length > 2 && IsForwarderString(fw))
            {
                m.Forwarders[name] = fw;
            }

            m.Exports[name] = m.Base + rva;
        }
    }

    static bool IsForwarderString(string s) => s.All(c => c >= 0x20 && c < 0x7F) && s.IndexOf('.') > 0;

    /// <summary>Finds a module; loads real DLLs from the EXE folder, otherwise built-in .NET DLLs.</summary>
    public Module? LoadModule(string name)
    {
        string file = Path.GetFileName(name.Replace('\\', '/'));
        if (!Path.HasExtension(file))
        {
            file += ".dll";
        }

        var existing = Modules.FirstOrDefault(m => string.Equals(m.Name, file, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            return existing;
        }

        string norm = ApiRegistry.NormalizeDll(file);
        bool builtin = Api.IsBuiltinDll(file);
        if (!builtin)
        {
            string? host = FindDllOnDisk(file, name);
            if (host != null)
            {
                return LoadPeDll(file, host);
            }

            return null;
        }
        var mod = new Module { Name = file };
        mod.Base = Space.Allocate(0, 0x1000, true, 0x02, AddressSpace.MEM_IMAGE, file);
        Mem.Write16(mod.Base, 0x5A4D); // "MZ"
        mod.Initialized = true;
        Modules.Add(mod);
        _ = norm;
        return mod;
    }

    string? FindDllOnDisk(string file, string requested)
    {
        var dirs = new List<string> { Path.GetDirectoryName(MainModule.HostPath)!, Directory.GetCurrentDirectory(), Path.Combine(Paths.CDrive, "windows", "system32") };
        if (requested.Contains('\\') || requested.Contains('/'))
        {
            string h = Paths.ToHost(requested);
            if (File.Exists(h))
            {
                return h;
            }
        }
        foreach (var dir in dirs)
        {
            if (!Directory.Exists(dir))
            {
                continue;
            }

            var hit = Directory.EnumerateFiles(dir).FirstOrDefault(f => string.Equals(Path.GetFileName(f), file, StringComparison.OrdinalIgnoreCase));
            if (hit != null)
            {
                return hit;
            }
        }
        return null;
    }

    Module LoadPeDll(string file, string hostPath)
    {
        var img = new PeImage(File.ReadAllBytes(hostPath));
        img.Map(Space, file);
        var mod = new Module { Name = file, Base = img.ImageBase, Image = img, HostPath = hostPath };
        Modules.Add(mod);
        ReadExports(mod);
        if (Options.Trace)
        {
            Log($"[load] {file} -> 0x{img.ImageBase:X8} ({hostPath})");
        }

        ResolveImports(mod);
        SetupTlsForDll(img);
        return mod;
    }

    void SetupTlsForDll(PeImage img)
    {
        if (img.TlsDirRva != 0 && Options.Trace)
        {
            Log("[warn] DLL with static TLS – only partially supported");
        }
    }

    /// <summary>Calls DllMain(DLL_PROCESS_ATTACH) of all DLLs not yet initialized.</summary>
    public void InitializeModules()
    {
        foreach (var m in Modules.ToList())
        {
            if (m.Initialized || m.Image == null || m == MainModule)
            {
                continue;
            }

            m.Initialized = true;
            foreach (var cb in TlsCallbacks(m.Image))
            {
                CallGuest(cb, m.Base, 1, 0);
            }

            if (m.Image.EntryPointRva != 0)
            {
                uint ok = CallGuest(m.Base + m.Image.EntryPointRva, m.Base, 1, 0);
                if (ok == 0)
                {
                    throw new UnhandledGuestException($"DllMain of {m.Name} reported failure (FALSE).", 0xC0000142);
                }
            }
        }
    }

    public uint GetExport(Module m, string name)
    {
        if (m.Image == null)
        {
            return Api.Resolve(m.Name, name, false);
        }

        if (m.Forwarders.TryGetValue(name, out var fw))
        {
            int dot = fw.IndexOf('.');
            var target = LoadModule(fw[..dot] + ".dll");
            return target == null ? 0 : GetExport(target, fw[(dot + 1)..]);
        }
        return m.Exports.TryGetValue(name, out var a) ? a : 0;
    }

    public uint GetExportByOrdinal(Module m, ushort ord)
    {
        if (m.Image == null)
        {
            return Api.Resolve(m.Name, "#" + ord, false);
        }

        return m.OrdinalExports.TryGetValue(ord, out var a) ? a : 0;
    }

    public Module? ModuleByHandle(uint h) => h == 0 ? MainModule : Modules.FirstOrDefault(m => m.Base == h);

    void ResolveImports(Module mod)
    {
        foreach (var imp in mod.Image!.Imports)
        {
            uint addr;
            var target = LoadModule(imp.Dll);
            if (target == null)
            {
                throw new DllNotFoundException($"Required DLL '{imp.Dll}' was neither found in the program folder nor is it implemented in the emulator.");
            }

            if (target.Image != null)
            {
                addr = imp.Name != null ? GetExport(target, imp.Name) : GetExportByOrdinal(target, imp.Ordinal);
                if (addr == 0)
                {
                    throw new EntryPointNotFoundException($"Entry point {imp} not found in {target.HostPath}.");
                }
            }
            else
            {
                addr = Api.Resolve(imp.Dll, imp.Name ?? "#" + imp.Ordinal, true);
            }
            Mem.Write32(imp.IatAddress, addr);
        }
    }

    // ------------------------------------------------------------------ Execution

    /// <summary>Raised once when the program ends (normally or not), e.g. to save the registry.</summary>
    public event Action? Exiting;

    public int Run()
    {
        try
        {
            InitializeModules();
            var img = MainModule.Image!;
            foreach (var cb in TlsCallbacks(img))
            {
                CallGuest(cb, img.ImageBase, 1, 0);
            }

            uint r = CallGuest(img.ImageBase + img.EntryPointRva);
            ExitCode = (int)r;
            RunAtExit();
        }
        catch (ProcessExitException e)
        {
            ExitCode = e.Code;
        }
        catch (UnimplementedApiException e)
        {
            Console.Flush();
            Log("");
            Log($"sharp86: {e.Message}");
            Log("  -> This function still has to be implemented in .NET (see src/Sharp86.<Dll>/).");
            ExitCode = 0x7F;
        }
        catch (UnhandledGuestException e)
        {
            Console.Flush();
            Log("");
            Log("sharp86: " + e.Message);
            Log("  " + Cpu);
            ExitCode = unchecked((int)e.Code);
        }
        finally
        {
            Console.Flush();
            if (State.TryGetValue("crt.flushall", out var f) && f is Action a)
            {
                try
                {
                    a();
                }
                catch { }
            }
            try
            {
                Exiting?.Invoke();
            }
            catch (Exception ex)
            {
                Log("sharp86: " + ex.Message);
            }
        }
        return ExitCode;
    }

    public void RunAtExit()
    {
        while (AtExit.Count > 0)
        {
            uint fn = AtExit[^1];
            AtExit.RemoveAt(AtExit.Count - 1);
            CallGuest(fn);
        }
    }

    sealed class GateUnwind(int frame) : Exception
    {
        public int Frame { get; } = frame;
    }

    /// <summary>Calls guest code (cdecl or stdcall) and returns as soon as it returns via "ret".</summary>
    public uint CallGuest(uint addr, params uint[] args) => CallGuestOnStack(addr, 0, args);

    public uint CallGuestOnStack(uint addr, uint stackTop, params uint[] args)
    {
        var cpu = Cpu;
        uint savedEsp = cpu.R[X86Cpu.ESP], savedEip = cpu.Eip;
        if (stackTop != 0)
        {
            cpu.R[X86Cpu.ESP] = stackTop;
        }

        uint high = cpu.R[X86Cpu.ESP];
        for (int i = args.Length - 1; i >= 0; i--)
        {
            cpu.Push32(args[i]);
        }

        cpu.Push32(Api.ReturnGate);
        uint gateSlot = cpu.R[X86Cpu.ESP];
        cpu.Eip = addr;
        _frames.Add((gateSlot + 4, high));
        int myFrame = _frames.Count - 1;
        try
        {
            RunLoop(myFrame);
        }
        catch (GateUnwind gu) when (gu.Frame == myFrame) { }
        finally
        {
            if (_frames.Count > myFrame)
            {
                _frames.RemoveRange(myFrame, _frames.Count - myFrame);
            }
        }
        uint result = cpu.R[X86Cpu.EAX];
        cpu.R[X86Cpu.ESP] = savedEsp;
        cpu.Eip = savedEip;
        return result;
    }

    void RunLoop(int myFrame)
    {
        var cpu = Cpu;
        while (true)
        {
            try
            {
                while (cpu.Eip < ApiRegistry.ThunkBase)
                {
                    cpu.Run(ApiRegistry.ThunkBase, 4096);
                    if (Async.Active)
                    {
                        Async.Service();
                    }
                }
                uint eip = cpu.Eip;
                if (eip == Api.ReturnGate)
                {
                    uint esp = cpu.R[X86Cpu.ESP];
                    for (int f = _frames.Count - 1; f >= 0; f--)
                    {
                        var (low, high) = _frames[f];
                        if (esp >= low && esp <= high)
                        {
                            if (f == myFrame)
                            {
                                return;
                            }

                            throw new GateUnwind(f);
                        }
                    }
                    if (esp > _frames[myFrame].high)
                    {
                        throw new GateUnwind(0);
                    }

                    return;
                }
                Api.Dispatch(eip);
            }
            catch (MemoryFault f)
            {
                cpu.Eip = cpu.InstrStart;
                RaiseException(GuestException.AccessViolation, 0, cpu.InstrStart, [f.IsWrite ? 1u : 0u, f.Address],
                    $"Access violation {(f.IsWrite ? "writing to" : "reading from")} 0x{f.Address:X8} at EIP=0x{cpu.InstrStart:X8}");
            }
            catch (GuestException g)
            {
                uint at = g.Code == GuestException.AccessViolation && g.Info.Length == 2 && g.Info[0] == 8 ? g.Info[1] : cpu.Eip;
                RaiseException(g.Code, 0, at, g.Info, g.Message);
            }
        }
    }

    // ------------------------------------------------------------------ Structured Exception Handling

    public const int ContextSize = 0x2CC;

    public void SaveContext(uint ctx)
    {
        Mem.Fill(ctx, 0, ContextSize);
        Mem.Write32(ctx, 0x1003F);
        Mem.Write32(ctx + 0x8C, 0x2B);
        Mem.Write32(ctx + 0x90, 0x53);
        Mem.Write32(ctx + 0x94, 0x2B);
        Mem.Write32(ctx + 0x98, 0x2B);
        Mem.Write32(ctx + 0x9C, Cpu.R[X86Cpu.EDI]);
        Mem.Write32(ctx + 0xA0, Cpu.R[X86Cpu.ESI]);
        Mem.Write32(ctx + 0xA4, Cpu.R[X86Cpu.EBX]);
        Mem.Write32(ctx + 0xA8, Cpu.R[X86Cpu.EDX]);
        Mem.Write32(ctx + 0xAC, Cpu.R[X86Cpu.ECX]);
        Mem.Write32(ctx + 0xB0, Cpu.R[X86Cpu.EAX]);
        Mem.Write32(ctx + 0xB4, Cpu.R[X86Cpu.EBP]);
        Mem.Write32(ctx + 0xB8, Cpu.Eip);
        Mem.Write32(ctx + 0xBC, 0x23);
        Mem.Write32(ctx + 0xC0, Cpu.Eflags);
        Mem.Write32(ctx + 0xC4, Cpu.R[X86Cpu.ESP]);
        Mem.Write32(ctx + 0xC8, 0x2B);
    }

    public void LoadContext(uint ctx)
    {
        Cpu.R[X86Cpu.EDI] = Mem.Read32(ctx + 0x9C);
        Cpu.R[X86Cpu.ESI] = Mem.Read32(ctx + 0xA0);
        Cpu.R[X86Cpu.EBX] = Mem.Read32(ctx + 0xA4);
        Cpu.R[X86Cpu.EDX] = Mem.Read32(ctx + 0xA8);
        Cpu.R[X86Cpu.ECX] = Mem.Read32(ctx + 0xAC);
        Cpu.R[X86Cpu.EAX] = Mem.Read32(ctx + 0xB0);
        Cpu.R[X86Cpu.EBP] = Mem.Read32(ctx + 0xB4);
        Cpu.Eip = Mem.Read32(ctx + 0xB8);
        Cpu.Eflags = Mem.Read32(ctx + 0xC0);
        Cpu.R[X86Cpu.ESP] = Mem.Read32(ctx + 0xC4);
    }

    int _exceptionDepth;

    /// <summary>
    /// Like KiUserExceptionDispatcher: builds EXCEPTION_RECORD + CONTEXT on the guest stack and calls the
    /// SEH handlers of the fs:[0] chain. Returns when execution is to continue
    /// (CPU state taken from the CONTEXT); otherwise the process is terminated.
    /// </summary>
    public void RaiseException(uint code, uint flags, uint address, uint[] info, string message)
    {
        if (Options.Trace)
        {
            Log($"[seh] exception 0x{code:X8} at 0x{address:X8}: {message}");
        }

        if (++_exceptionDepth > 32)
        {
            throw new UnhandledGuestException("Recursive exceptions – aborting. " + message, code);
        }

        try
        {
            uint esp = Cpu.R[X86Cpu.ESP];
            if (esp - StackLimit < 0x4000 && esp > StackLimit) // stack almost full
            {
                throw new UnhandledGuestException("Stack overflow: " + message, GuestException.StackOverflow);
            }

            uint ctx = (esp - ContextSize - 64) & ~15u;
            uint rec = ctx - 0x50;
            uint ptrs = rec - 8;
            uint scratch = ptrs - 16;
            SaveContext(ctx);
            Mem.Fill(rec, 0, 0x50);
            Mem.Write32(rec, code);
            Mem.Write32(rec + 4, flags);
            Mem.Write32(rec + 12, address);
            int n = Math.Min(info.Length, 15);
            Mem.Write32(rec + 16, (uint)n);
            for (int i = 0; i < n; i++)
            {
                Mem.Write32(rec + 20 + (uint)i * 4, info[i]);
            }

            Mem.Write32(ptrs, rec);
            Mem.Write32(ptrs + 4, ctx);
            Cpu.R[X86Cpu.ESP] = scratch;

            uint frame = Mem.Read32(TebAddr);
            int guard = 0;
            while (frame != 0xFFFFFFFF && frame != 0 && guard++ < 10000)
            {
                if (!Mem.IsRangeMapped(frame, 8) || frame < StackLimit || frame >= StackTop)
                {
                    break;
                }

                uint handler = Mem.Read32(frame + 4);
                uint disp = CallGuest(handler, rec, frame, ctx, scratch);
                if (disp == 0) // ExceptionContinueExecution
                {
                    if ((flags & 1) != 0)
                    {
                        throw new UnhandledGuestException("Non-continuable exception was continued: " + message, 0xC0000025);
                    }

                    LoadContext(ctx);
                    return;
                }
                frame = Mem.Read32(frame);
            }

            if (TopLevelFilter != 0)
            {
                uint r = CallGuest(TopLevelFilter, ptrs);
                if (r == 0xFFFFFFFF)
                {
                    LoadContext(ctx);
                    return;
                }
            }
            throw new UnhandledGuestException($"Unhandled exception 0x{code:X8}: {message}", code);
        }
        finally
        {
            _exceptionDepth--;
        }
    }

    /// <summary>RtlUnwind: calls the handlers up to the target frame with EXCEPTION_UNWINDING and removes them.</summary>
    public void Unwind(uint targetFrame, uint excRecord)
    {
        uint rec = excRecord;
        if (rec == 0)
        {
            rec = (Cpu.R[X86Cpu.ESP] - 0x200) & ~15u;
            Mem.Fill(rec, 0, 0x50);
            Mem.Write32(rec, 0xC0000027); // STATUS_UNWIND
        }
        Mem.Write32(rec + 4, Mem.Read32(rec + 4) | (targetFrame == 0 ? 6u : 2u));
        uint ctx = (Cpu.R[X86Cpu.ESP] - 0x600) & ~15u;
        SaveContext(ctx);
        uint frame = Mem.Read32(TebAddr);
        while (frame != 0xFFFFFFFF && frame != targetFrame && frame != 0)
        {
            if (!Mem.IsRangeMapped(frame, 8))
            {
                break;
            }

            uint handler = Mem.Read32(frame + 4);
            uint saveEsp = Cpu.R[X86Cpu.ESP];
            Cpu.R[X86Cpu.ESP] = ctx - 32;
            CallGuest(handler, rec, frame, ctx, 0);
            Cpu.R[X86Cpu.ESP] = saveEsp;
            frame = Mem.Read32(frame);
            Mem.Write32(TebAddr, frame);
        }
    }

    // ------------------------------------------------------------------ Helpers for API implementations

    public uint AllocAnsi(string s)
    {
        uint a = ProcessHeap.Alloc((uint)s.Length + 1);
        Mem.WriteAnsi(a, s);
        return a;
    }
    public uint AllocUtf16(string s)
    {
        uint a = ProcessHeap.Alloc((uint)(s.Length + 1) * 2);
        Mem.WriteUtf16(a, s);
        return a;
    }

    /// <summary>ANSI code page (1252) &lt;-&gt; .NET string.</summary>
    public static readonly Encoding Ansi = InitAnsi();
    static Encoding InitAnsi()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }

    public string ReadAnsiString(uint a) => a == 0 ? "" : Ansi.GetString(Mem.ReadBytes(a, Mem.StrLen(a)));

    public void WriteAnsiString(uint a, string s, bool terminate = true)
    {
        var b = Ansi.GetBytes(s);
        Mem.Write(a, b);
        if (terminate)
        {
            Mem.Write8(a + (uint)b.Length, 0);
        }
    }
}
