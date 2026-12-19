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
    public string HostPath = string.Empty;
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
    public string ExeWinPath { get; private set; } = string.Empty;
    public string CommandLine { get; private set; } = string.Empty;

    public uint StdIn;
    public uint StdOut;
    public uint StdErr;
    public uint TopLevelFilter;
    public int ExitCode;
    public readonly uint ProcessId = 0x1000 + (((uint)System.Environment.ProcessId % 0x1000) * 4);
    public readonly uint ThreadId = 0x2004;

    public SortedDictionary<string, string> Environment { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<uint> AtExit { get; } = [];

    private readonly List<(uint low, uint high)> frames = [];

    public Emulator(EmulatorOptions options)
    {
        this.Options = options;
        Sharp86.Api.W.E = this;
        System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        this.Space = new AddressSpace(this.Mem);
        this.Cpu = new X86Cpu(this.Mem);
        if (options.Jit && System.Environment.GetEnvironmentVariable("SHARP86_JIT") != "0")
        {
            this.Cpu.Jit = new Sharp86.Cpu.Jit.BlockJit(this.Cpu);
        }

        this.Api = new ApiRegistry(this, options.ApiAssemblies) { Trace = options.Trace };
        this.Host = options.Host ?? new Sharp86.Host.HeadlessHost();
        this.Async = new AsyncScheduler(this);
        this.Com = new ComRegistry(this);
        this.Paths = new PathMapper(options.CDrive ?? Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".sharp86", "drive_c"));

        // Map the thunk range (filled with INT3) so that reads of function addresses do not crash
        this.Mem.Map(ApiRegistry.ThunkBase, 0x100000);
        this.Mem.Fill(ApiRegistry.ThunkBase, 0xCC, 0x100000);
        this.ProcessHeapHandle = this.Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "heap-handle");
        this.ProcessHeap = new Heap(this.Space, "process");
        this.Heaps[this.ProcessHeapHandle] = this.ProcessHeap;
        this.StdIn = this.Handles.Add(new FileObject { Console = ConsoleKind.In });
        this.StdOut = this.Handles.Add(new FileObject { Console = ConsoleKind.Out });
        this.StdErr = this.Handles.Add(new FileObject { Console = ConsoleKind.Err });
    }

    private static readonly long StartTicks = System.Environment.TickCount64;

    /// <summary>Milliseconds "since boot" as reported by GetTickCount/timeGetTime (starts at one hour).</summary>
    public uint TickCount => (uint)(System.Environment.TickCount64 - StartTicks + 3_600_000);

    public void Log(string s)
    {
        this.Console.Flush();
        this.Options.Log.WriteLine(s);
    }

    public uint LastError
    {
        get => this.Mem.Read32(this.TebAddr + 0x34);
        set => this.Mem.Write32(this.TebAddr + 0x34, value);
    }

    // ------------------------------------------------------------------ Loading

    public void Load()
    {
        string exe = Path.GetFullPath(this.Options.ExePath);
        var image = new PeImage(File.ReadAllBytes(exe));
        if (image.IsDll)
        {
            throw new BadImageFormatException("The file is a DLL, not an EXE.");
        }

        image.Map(this.Space, Path.GetFileName(exe));
        this.MainModule = new Module { Name = Path.GetFileName(exe), Base = image.ImageBase, Image = image, HostPath = exe };
        this.ReadExports(this.MainModule);
        this.Modules.Add(this.MainModule);
        this.ExeWinPath = this.Paths.ToWin(exe);

        var argv = new List<string> { this.ExeWinPath };
        argv.AddRange(this.Options.Args);
        this.CommandLine = string.Join(' ', argv.Select(QuoteArg));

        foreach (System.Collections.DictionaryEntry kv in System.Environment.GetEnvironmentVariables())
        {
            string k = (string)kv.Key;
            if (k is "PATH" or "PWD" or "OLDPWD" or "_" || k.StartsWith("DYLD_"))
            {
                continue;
            }

            this.Environment[k] = (string)kv.Value!;
        }

        this.Environment["PATH"] = @"C:\windows\system32;C:\windows";
        this.Environment["OS"] = "Windows_NT";
        this.Environment["SystemRoot"] = @"C:\windows";
        this.Environment["windir"] = @"C:\windows";
        this.Environment["SystemDrive"] = "C:";
        this.Environment["TEMP"] = this.Environment["TMP"] = @"C:\windows\temp";
        this.Environment["USERNAME"] = System.Environment.UserName;
        this.Environment["COMPUTERNAME"] = System.Environment.MachineName.ToUpperInvariant();
        this.Environment["USERPROFILE"] = this.Paths.ToWin(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile));
        this.Environment["PROCESSOR_ARCHITECTURE"] = "x86";
        this.Environment["NUMBER_OF_PROCESSORS"] = "1";

        this.SetupThreadAndProcessBlocks(image);
        this.ResolveImports(this.MainModule);
        this.SetupTls(image);
    }

    private static string QuoteArg(string a) => a.Length > 0 && !a.Any(c => c == ' ' || c == '\t' || c == '"') ? a : "\"" + a.Replace("\"", "\\\"") + "\"";

    private void SetupThreadAndProcessBlocks(PeImage image)
    {
        uint stackSize = Math.Clamp(image.StackReserve, 0x100000u, 0x4000000u);
        uint stack = this.Space.Allocate(0, stackSize, true, 0x04, AddressSpace.MEM_PRIVATE, "stack");
        this.StackLimit = stack;
        this.StackTop = stack + stackSize;
        this.Cpu.R[X86Cpu.ESP] = this.StackTop - 16;
        this.Cpu.R[X86Cpu.EBP] = 0;

        this.TebAddr = this.Space.Allocate(0x7FFDE000, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "TEB");
        if (this.TebAddr == 0)
        {
            this.TebAddr = this.Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "TEB");
        }

        this.PebAddr = this.Space.Allocate(0x7FFDF000, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "PEB");
        if (this.PebAddr == 0)
        {
            this.PebAddr = this.Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "PEB");
        }

        this.Cpu.FsBase = this.TebAddr;

        this.Mem.Write32(this.TebAddr + 0x00, 0xFFFFFFFF);    // SEH chain empty
        this.Mem.Write32(this.TebAddr + 0x04, this.StackTop);
        this.Mem.Write32(this.TebAddr + 0x08, this.StackLimit);
        this.Mem.Write32(this.TebAddr + 0x18, this.TebAddr);       // Self
        this.Mem.Write32(this.TebAddr + 0x20, this.ProcessId);
        this.Mem.Write32(this.TebAddr + 0x24, this.ThreadId);
        this.Mem.Write32(this.TebAddr + 0x30, this.PebAddr);

        this.Mem.Write32(this.PebAddr + 0x08, image.ImageBase);
        uint ldr = this.PebAddr + 0x800;
        this.Mem.Write32(ldr, 0x30);
        this.Mem.Write8(ldr + 4, 1);
        for (uint o = 0x0C; o <= 0x1C; o += 8)
        {
            this.Mem.Write32(ldr + o, ldr + o);
            this.Mem.Write32(ldr + o + 4, ldr + o);
        }

        this.Mem.Write32(this.PebAddr + 0x0C, ldr);

        // RTL_USER_PROCESS_PARAMETERS with ImagePathName and CommandLine
        uint pp = this.ProcessHeap.Alloc(0x300, true);
        uint img = this.ProcessHeap.Alloc((uint)(this.ExeWinPath.Length + 1) * 2);
        this.Mem.WriteUtf16(img, this.ExeWinPath);
        uint cmd = this.ProcessHeap.Alloc((uint)(this.CommandLine.Length + 1) * 2);
        this.Mem.WriteUtf16(cmd, this.CommandLine);
        this.Mem.Write32(pp, 0x300);
        this.Mem.Write32(pp + 8, 1);
        this.Mem.Write16(pp + 0x38, (ushort)(this.ExeWinPath.Length * 2));
        this.Mem.Write16(pp + 0x3A, (ushort)((this.ExeWinPath.Length * 2) + 2));
        this.Mem.Write32(pp + 0x3C, img);
        this.Mem.Write16(pp + 0x40, (ushort)(this.CommandLine.Length * 2));
        this.Mem.Write16(pp + 0x42, (ushort)((this.CommandLine.Length * 2) + 2));
        this.Mem.Write32(pp + 0x44, cmd);
        this.Mem.Write32(this.PebAddr + 0x10, pp);
        this.Mem.Write32(this.PebAddr + 0x18, this.ProcessHeapHandle);
        this.Mem.Write32(this.PebAddr + 0x64, 1);             // NumberOfProcessors
        var ver = this.Options.WindowsVersion;
        this.Mem.Write32(this.PebAddr + 0xA4, (uint)ver.Major);  // OSMajorVersion (default: Windows 10)
        this.Mem.Write32(this.PebAddr + 0xA8, (uint)ver.Minor);
        this.Mem.Write16(this.PebAddr + 0xAC, (ushort)ver.Build);
        this.Mem.Write32(this.PebAddr + 0xB0, 2);
    }

    private void SetupTls(PeImage image)
    {
        if (image.TlsDirRva == 0)
        {
            return;
        }

        uint dir = image.ImageBase + image.TlsDirRva;
        uint start = this.Mem.Read32(dir), end = this.Mem.Read32(dir + 4), indexAddr = this.Mem.Read32(dir + 8);
        uint zeroFill = this.Mem.Read32(dir + 16);
        uint size = end - start + zeroFill;
        uint block = this.ProcessHeap.Alloc(Math.Max(size, 4), true);
        if (end > start)
        {
            this.Mem.Copy(block, start, end - start);
        }

        uint array = this.ProcessHeap.Alloc(64 * 4, true);
        this.Mem.Write32(array, block);
        this.Mem.Write32(this.TebAddr + 0x2C, array);
        if (indexAddr != 0)
        {
            this.Mem.Write32(indexAddr, 0);
        }
    }

    private IEnumerable<uint> TlsCallbacks(PeImage image)
    {
        if (image.TlsDirRva == 0)
        {
            yield break;
        }

        uint cb = this.Mem.Read32(image.ImageBase + image.TlsDirRva + 12);
        if (cb == 0)
        {
            yield break;
        }

        for (uint p = cb; ; p += 4)
        {
            uint f = this.Mem.Read32(p);
            if (f == 0)
            {
                yield break;
            }

            yield return f;
        }
    }

    private void ReadExports(Module m)
    {
        var img = m.Image!;
        if (img.ExportDirRva == 0)
        {
            return;
        }

        uint d = m.Base + img.ExportDirRva;
        uint ordBase = this.Mem.Read32(d + 16), nFuncs = this.Mem.Read32(d + 20), nNames = this.Mem.Read32(d + 24);
        uint funcs = m.Base + this.Mem.Read32(d + 28), names = m.Base + this.Mem.Read32(d + 32), ords = m.Base + this.Mem.Read32(d + 36);

        // export directory bounds for forwarders
        uint expStart = img.ExportDirRva;
        uint expEnd = expStart + 0x10000;
        for (uint i = 0; i < nFuncs; i++)
        {
            uint rva = this.Mem.Read32(funcs + (i * 4));
            if (rva == 0)
            {
                continue;
            }

            m.OrdinalExports[(ushort)(ordBase + i)] = m.Base + rva;
        }

        for (uint i = 0; i < nNames; i++)
        {
            string name = this.Mem.ReadAnsi(m.Base + this.Mem.Read32(names + (i * 4)));
            ushort idx = this.Mem.Read16(ords + (i * 2));
            uint rva = this.Mem.Read32(funcs + (idx * 4u));
            if (rva >= expStart && rva < expEnd && this.Mem.ReadAnsi(m.Base + rva, 128) is var fw && fw.Contains('.') && !fw.Contains(' ') && fw.Length > 2 && IsForwarderString(fw))
            {
                m.Forwarders[name] = fw;
            }

            m.Exports[name] = m.Base + rva;
        }
    }

    private static bool IsForwarderString(string s) => s.All(c => c >= 0x20 && c < 0x7F) && s.IndexOf('.') > 0;

    /// <summary>Finds a module; loads real DLLs from the EXE folder, otherwise built-in .NET DLLs.</summary>
    public Module? LoadModule(string name)
    {
        string file = Path.GetFileName(name.Replace('\\', '/'));
        if (!Path.HasExtension(file))
        {
            file += ".dll";
        }

        var existing = this.Modules.FirstOrDefault(m => string.Equals(m.Name, file, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            return existing;
        }

        string norm = ApiRegistry.NormalizeDll(file);
        bool builtin = this.Api.IsBuiltinDll(file);
        if (!builtin)
        {
            string? host = this.FindDllOnDisk(file, name);
            if (host != null)
            {
                return this.LoadPeDll(file, host);
            }

            return null;
        }

        var mod = new Module { Name = file };
        mod.Base = this.Space.Allocate(0, 0x1000, true, 0x02, AddressSpace.MEM_IMAGE, file);
        this.Mem.Write16(mod.Base, 0x5A4D); // "MZ"
        mod.Initialized = true;
        this.Modules.Add(mod);
        _ = norm;
        return mod;
    }

    private string? FindDllOnDisk(string file, string requested)
    {
        var dirs = new List<string> { Path.GetDirectoryName(this.MainModule.HostPath)!, Directory.GetCurrentDirectory(), Path.Combine(this.Paths.CDrive, "windows", "system32") };
        if (requested.Contains('\\') || requested.Contains('/'))
        {
            string h = this.Paths.ToHost(requested);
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

    private Module LoadPeDll(string file, string hostPath)
    {
        var img = new PeImage(File.ReadAllBytes(hostPath));
        img.Map(this.Space, file);
        var mod = new Module { Name = file, Base = img.ImageBase, Image = img, HostPath = hostPath };
        this.Modules.Add(mod);
        this.ReadExports(mod);
        if (this.Options.Trace)
        {
            this.Log($"[load] {file} -> 0x{img.ImageBase:X8} ({hostPath})");
        }

        this.ResolveImports(mod);
        this.SetupTlsForDll(img);
        return mod;
    }

    private void SetupTlsForDll(PeImage img)
    {
        if (img.TlsDirRva != 0 && this.Options.Trace)
        {
            this.Log("[warn] DLL with static TLS – only partially supported");
        }
    }

    /// <summary>Calls DllMain(DLL_PROCESS_ATTACH) of all DLLs not yet initialized.</summary>
    public void InitializeModules()
    {
        foreach (var m in this.Modules.ToList())
        {
            if (m.Initialized || m.Image == null || m == this.MainModule)
            {
                continue;
            }

            m.Initialized = true;
            foreach (var cb in this.TlsCallbacks(m.Image))
            {
                this.CallGuest(cb, m.Base, 1, 0);
            }

            if (m.Image.EntryPointRva != 0)
            {
                uint ok = this.CallGuest(m.Base + m.Image.EntryPointRva, m.Base, 1, 0);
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
            return this.Api.Resolve(m.Name, name, false);
        }

        if (m.Forwarders.TryGetValue(name, out var fw))
        {
            int dot = fw.IndexOf('.');
            var target = this.LoadModule(fw[..dot] + ".dll");
            return target == null ? 0 : this.GetExport(target, fw[(dot + 1)..]);
        }

        return m.Exports.TryGetValue(name, out var a) ? a : 0;
    }

    public uint GetExportByOrdinal(Module m, ushort ord)
    {
        if (m.Image == null)
        {
            return this.Api.Resolve(m.Name, "#" + ord, false);
        }

        return m.OrdinalExports.TryGetValue(ord, out var a) ? a : 0;
    }

    public Module? ModuleByHandle(uint h) => h == 0 ? this.MainModule : this.Modules.FirstOrDefault(m => m.Base == h);

    private void ResolveImports(Module mod)
    {
        foreach (var imp in mod.Image!.Imports)
        {
            uint addr;
            var target = this.LoadModule(imp.Dll);
            if (target == null)
            {
                throw new DllNotFoundException($"Required DLL '{imp.Dll}' was neither found in the program folder nor is it implemented in the emulator.");
            }

            if (target.Image != null)
            {
                addr = imp.Name != null ? this.GetExport(target, imp.Name) : this.GetExportByOrdinal(target, imp.Ordinal);
                if (addr == 0)
                {
                    throw new EntryPointNotFoundException($"Entry point {imp} not found in {target.HostPath}.");
                }
            }
            else
            {
                addr = this.Api.Resolve(imp.Dll, imp.Name ?? "#" + imp.Ordinal, true);
            }

            this.Mem.Write32(imp.IatAddress, addr);
        }
    }

    // ------------------------------------------------------------------ Execution

    /// <summary>Raised once when the program ends (normally or not), e.g. to save the registry.</summary>
    public event Action? Exiting;

    public int Run()
    {
        try
        {
            this.InitializeModules();
            var img = this.MainModule.Image!;
            foreach (var cb in this.TlsCallbacks(img))
            {
                this.CallGuest(cb, img.ImageBase, 1, 0);
            }

            uint r = this.CallGuest(img.ImageBase + img.EntryPointRva);
            this.ExitCode = (int)r;
            this.RunAtExit();
        }
        catch (ProcessExitException e)
        {
            this.ExitCode = e.Code;
        }
        catch (UnimplementedApiException e)
        {
            this.Console.Flush();
            this.Log(string.Empty);
            this.Log($"sharp86: {e.Message}");
            this.Log("  -> This function still has to be implemented in .NET (see src/Sharp86.<Dll>/).");
            this.ExitCode = 0x7F;
        }
        catch (UnhandledGuestException e)
        {
            this.Console.Flush();
            this.Log(string.Empty);
            this.Log("sharp86: " + e.Message);
            this.Log("  " + this.Cpu);
            this.ExitCode = unchecked((int)e.Code);
        }
        finally
        {
            this.Console.Flush();
            if (this.State.TryGetValue("crt.flushall", out var f) && f is Action a)
            {
                try
                {
                    a();
                }
                catch { }
            }

            try
            {
                this.Exiting?.Invoke();
            }
            catch (Exception ex)
            {
                this.Log("sharp86: " + ex.Message);
            }
        }

        return this.ExitCode;
    }

    public void RunAtExit()
    {
        while (this.AtExit.Count > 0)
        {
            uint fn = this.AtExit[^1];
            this.AtExit.RemoveAt(this.AtExit.Count - 1);
            this.CallGuest(fn);
        }
    }

    private sealed class GateUnwind(int frame) : Exception
    {
        public int Frame { get; } = frame;
    }

    /// <summary>Calls guest code (cdecl or stdcall) and returns as soon as it returns via "ret".</summary>
    public uint CallGuest(uint addr, params uint[] args) => this.CallGuestOnStack(addr, 0, args);

    public uint CallGuestOnStack(uint addr, uint stackTop, params uint[] args)
    {
        var cpu = this.Cpu;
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

        cpu.Push32(this.Api.ReturnGate);
        uint gateSlot = cpu.R[X86Cpu.ESP];
        cpu.Eip = addr;
        this.frames.Add((gateSlot + 4, high));
        int myFrame = this.frames.Count - 1;
        try
        {
            this.RunLoop(myFrame);
        }
        catch (GateUnwind gu) when (gu.Frame == myFrame) { }
        finally
        {
            if (this.frames.Count > myFrame)
            {
                this.frames.RemoveRange(myFrame, this.frames.Count - myFrame);
            }
        }

        uint result = cpu.R[X86Cpu.EAX];
        cpu.R[X86Cpu.ESP] = savedEsp;
        cpu.Eip = savedEip;
        return result;
    }

    private void RunLoop(int myFrame)
    {
        var cpu = this.Cpu;
        while (true)
        {
            try
            {
                while (cpu.Eip < ApiRegistry.ThunkBase)
                {
                    cpu.Run(ApiRegistry.ThunkBase, 4096);
                    if (this.Async.Active)
                    {
                        this.Async.Service();
                    }
                }

                uint eip = cpu.Eip;
                if (eip == this.Api.ReturnGate)
                {
                    uint esp = cpu.R[X86Cpu.ESP];
                    for (int f = this.frames.Count - 1; f >= 0; f--)
                    {
                        var (low, high) = this.frames[f];
                        if (esp >= low && esp <= high)
                        {
                            if (f == myFrame)
                            {
                                return;
                            }

                            throw new GateUnwind(f);
                        }
                    }

                    if (esp > this.frames[myFrame].high)
                    {
                        throw new GateUnwind(0);
                    }

                    return;
                }

                this.Api.Dispatch(eip);
            }
            catch (MemoryFault f)
            {
                cpu.Eip = cpu.InstrStart;
                this.RaiseException(
                    GuestException.AccessViolation,
                    0,
                    cpu.InstrStart,
                    [f.IsWrite ? 1u : 0u, f.Address],
                    $"Access violation {(f.IsWrite ? "writing to" : "reading from")} 0x{f.Address:X8} at EIP=0x{cpu.InstrStart:X8}");
            }
            catch (GuestException g)
            {
                uint at = g.Code == GuestException.AccessViolation && g.Info.Length == 2 && g.Info[0] == 8 ? g.Info[1] : cpu.Eip;
                this.RaiseException(g.Code, 0, at, g.Info, g.Message);
            }
        }
    }

    // ------------------------------------------------------------------ Structured Exception Handling

    public const int ContextSize = 0x2CC;

    public void SaveContext(uint ctx)
    {
        this.Mem.Fill(ctx, 0, ContextSize);
        this.Mem.Write32(ctx, 0x1003F);
        this.Mem.Write32(ctx + 0x8C, 0x2B);
        this.Mem.Write32(ctx + 0x90, 0x53);
        this.Mem.Write32(ctx + 0x94, 0x2B);
        this.Mem.Write32(ctx + 0x98, 0x2B);
        this.Mem.Write32(ctx + 0x9C, this.Cpu.R[X86Cpu.EDI]);
        this.Mem.Write32(ctx + 0xA0, this.Cpu.R[X86Cpu.ESI]);
        this.Mem.Write32(ctx + 0xA4, this.Cpu.R[X86Cpu.EBX]);
        this.Mem.Write32(ctx + 0xA8, this.Cpu.R[X86Cpu.EDX]);
        this.Mem.Write32(ctx + 0xAC, this.Cpu.R[X86Cpu.ECX]);
        this.Mem.Write32(ctx + 0xB0, this.Cpu.R[X86Cpu.EAX]);
        this.Mem.Write32(ctx + 0xB4, this.Cpu.R[X86Cpu.EBP]);
        this.Mem.Write32(ctx + 0xB8, this.Cpu.Eip);
        this.Mem.Write32(ctx + 0xBC, 0x23);
        this.Mem.Write32(ctx + 0xC0, this.Cpu.Eflags);
        this.Mem.Write32(ctx + 0xC4, this.Cpu.R[X86Cpu.ESP]);
        this.Mem.Write32(ctx + 0xC8, 0x2B);
    }

    public void LoadContext(uint ctx)
    {
        this.Cpu.R[X86Cpu.EDI] = this.Mem.Read32(ctx + 0x9C);
        this.Cpu.R[X86Cpu.ESI] = this.Mem.Read32(ctx + 0xA0);
        this.Cpu.R[X86Cpu.EBX] = this.Mem.Read32(ctx + 0xA4);
        this.Cpu.R[X86Cpu.EDX] = this.Mem.Read32(ctx + 0xA8);
        this.Cpu.R[X86Cpu.ECX] = this.Mem.Read32(ctx + 0xAC);
        this.Cpu.R[X86Cpu.EAX] = this.Mem.Read32(ctx + 0xB0);
        this.Cpu.R[X86Cpu.EBP] = this.Mem.Read32(ctx + 0xB4);
        this.Cpu.Eip = this.Mem.Read32(ctx + 0xB8);
        this.Cpu.Eflags = this.Mem.Read32(ctx + 0xC0);
        this.Cpu.R[X86Cpu.ESP] = this.Mem.Read32(ctx + 0xC4);
    }

    private int exceptionDepth;

    /// <summary>
    /// Like KiUserExceptionDispatcher: builds EXCEPTION_RECORD + CONTEXT on the guest stack and calls the
    /// SEH handlers of the fs:[0] chain. Returns when execution is to continue
    /// (CPU state taken from the CONTEXT); otherwise the process is terminated.
    /// </summary>
    public void RaiseException(uint code, uint flags, uint address, uint[] info, string message)
    {
        if (this.Options.Trace)
        {
            this.Log($"[seh] exception 0x{code:X8} at 0x{address:X8}: {message}");
        }

        if (++this.exceptionDepth > 32)
        {
            throw new UnhandledGuestException("Recursive exceptions – aborting. " + message, code);
        }

        try
        {
            uint esp = this.Cpu.R[X86Cpu.ESP];
            if (esp - this.StackLimit < 0x4000 && esp > this.StackLimit)
            {
                // stack almost full
                throw new UnhandledGuestException("Stack overflow: " + message, GuestException.StackOverflow);
            }

            uint ctx = (esp - ContextSize - 64) & ~15u;
            uint rec = ctx - 0x50;
            uint ptrs = rec - 8;
            uint scratch = ptrs - 16;
            this.SaveContext(ctx);
            this.Mem.Fill(rec, 0, 0x50);
            this.Mem.Write32(rec, code);
            this.Mem.Write32(rec + 4, flags);
            this.Mem.Write32(rec + 12, address);
            int n = Math.Min(info.Length, 15);
            this.Mem.Write32(rec + 16, (uint)n);
            for (int i = 0; i < n; i++)
            {
                this.Mem.Write32(rec + 20 + ((uint)i * 4), info[i]);
            }

            this.Mem.Write32(ptrs, rec);
            this.Mem.Write32(ptrs + 4, ctx);
            this.Cpu.R[X86Cpu.ESP] = scratch;

            uint frame = this.Mem.Read32(this.TebAddr);
            int guard = 0;
            while (frame != 0xFFFFFFFF && frame != 0 && guard++ < 10000)
            {
                if (!this.Mem.IsRangeMapped(frame, 8) || frame < this.StackLimit || frame >= this.StackTop)
                {
                    break;
                }

                uint handler = this.Mem.Read32(frame + 4);
                uint disp = this.CallGuest(handler, rec, frame, ctx, scratch);
                if (disp == 0)
                {
                    // ExceptionContinueExecution
                    if ((flags & 1) != 0)
                    {
                        throw new UnhandledGuestException("Non-continuable exception was continued: " + message, 0xC0000025);
                    }

                    this.LoadContext(ctx);
                    return;
                }

                frame = this.Mem.Read32(frame);
            }

            if (this.TopLevelFilter != 0)
            {
                uint r = this.CallGuest(this.TopLevelFilter, ptrs);
                if (r == 0xFFFFFFFF)
                {
                    this.LoadContext(ctx);
                    return;
                }
            }

            throw new UnhandledGuestException($"Unhandled exception 0x{code:X8}: {message}", code);
        }
        finally
        {
            this.exceptionDepth--;
        }
    }

    /// <summary>RtlUnwind: calls the handlers up to the target frame with EXCEPTION_UNWINDING and removes them.</summary>
    public void Unwind(uint targetFrame, uint excRecord)
    {
        uint rec = excRecord;
        if (rec == 0)
        {
            rec = (this.Cpu.R[X86Cpu.ESP] - 0x200) & ~15u;
            this.Mem.Fill(rec, 0, 0x50);
            this.Mem.Write32(rec, 0xC0000027); // STATUS_UNWIND
        }

        this.Mem.Write32(rec + 4, this.Mem.Read32(rec + 4) | (targetFrame == 0 ? 6u : 2u));
        uint ctx = (this.Cpu.R[X86Cpu.ESP] - 0x600) & ~15u;
        this.SaveContext(ctx);
        uint frame = this.Mem.Read32(this.TebAddr);
        while (frame != 0xFFFFFFFF && frame != targetFrame && frame != 0)
        {
            if (!this.Mem.IsRangeMapped(frame, 8))
            {
                break;
            }

            uint handler = this.Mem.Read32(frame + 4);
            uint saveEsp = this.Cpu.R[X86Cpu.ESP];
            this.Cpu.R[X86Cpu.ESP] = ctx - 32;
            this.CallGuest(handler, rec, frame, ctx, 0);
            this.Cpu.R[X86Cpu.ESP] = saveEsp;
            frame = this.Mem.Read32(frame);
            this.Mem.Write32(this.TebAddr, frame);
        }
    }

    // ------------------------------------------------------------------ Helpers for API implementations

    public uint AllocAnsi(string s)
    {
        uint a = this.ProcessHeap.Alloc((uint)s.Length + 1);
        this.Mem.WriteAnsi(a, s);
        return a;
    }

    public uint AllocUtf16(string s)
    {
        uint a = this.ProcessHeap.Alloc((uint)(s.Length + 1) * 2);
        this.Mem.WriteUtf16(a, s);
        return a;
    }

    /// <summary>ANSI code page (1252) &lt;-&gt; .NET string.</summary>
    public static readonly Encoding Ansi = InitAnsi();

    private static Encoding InitAnsi()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }

    public string ReadAnsiString(uint a) => a == 0 ? string.Empty : Ansi.GetString(this.Mem.ReadBytes(a, this.Mem.StrLen(a)));

    public void WriteAnsiString(uint a, string s, bool terminate = true)
    {
        var b = Ansi.GetBytes(s);
        this.Mem.Write(a, b);
        if (terminate)
        {
            this.Mem.Write8(a + (uint)b.Length, 0);
        }
    }
}
