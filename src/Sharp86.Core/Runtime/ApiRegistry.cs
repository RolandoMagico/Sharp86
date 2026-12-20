using System.Reflection;
using System.Runtime.ExceptionServices;
using Sharp86.Cpu;

namespace Sharp86.Runtime;

/// <summary>
/// Knows all Windows functions implemented in C#. Every imported function gets a
/// "thunk" address in the reserved range starting at 0xF0000000. When the guest jumps there, instead of
/// x86 code the matching .NET method is executed.
/// </summary>
public sealed class ApiRegistry
{
    /// <summary>First address of the thunk range.</summary>
    public const uint ThunkBase = 0xF0000000;

    /// <summary>Distance between two thunks in bytes.</summary>
    public const uint ThunkStride = 16;

    /// <summary>Names of the DLLs implemented in .NET.</summary>
    public readonly HashSet<string> BuiltinDlls = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Log every API call.</summary>
    public bool Trace;

    /// <summary>Number of API calls so far.</summary>
    public long CallCount;

    private readonly Emulator emu;
    private readonly Dictionary<(string, string), MethodInfo> methods = new();
    private readonly Dictionary<(string, string), bool> cdecl = new();
    private readonly Dictionary<string, List<string>> byName = new(StringComparer.Ordinal);
    private readonly List<ApiEntry> thunks = [];
    private readonly Dictionary<(string, string), ApiEntry> resolved = new();

    /// <summary>Initializes a new instance of the <see cref="ApiRegistry"/> class with all DLL classes of the given assemblies.</summary>
    /// <param name="emu">The emulator.</param>
    /// <param name="apiAssemblies">Assemblies that contain DLL classes.</param>
    public ApiRegistry(Emulator emu, IEnumerable<Assembly> apiAssemblies)
    {
        this.emu = emu;
        this.thunks.Add(new ApiEntry { Dll = "<emu>", Name = "<return-gate>", Address = ThunkBase });

        // The core itself contributes the generic COM methods (IUnknown)
        foreach (var type in apiAssemblies.Append(typeof(ApiRegistry).Assembly).Distinct().SelectMany(a => a.GetTypes()))
        {
            if (type.GetCustomAttribute<DllAttribute>() is not { } d)
            {
                continue;
            }

            string dll = NormalizeDll(d.Name);
            this.BuiltinDlls.Add(dll);
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                this.Register(dll, d.Cdecl, m);
            }
        }
    }

    /// <summary>Gets the address of thunk 0, to which guest callbacks return.</summary>
    public uint ReturnGate => ThunkBase;

    /// <summary>Gets the number of implemented API functions (without COM methods).</summary>
    public int ImplementedCount => this.methods.Where(kv => !kv.Key.Item2.Contains("::"))
        .Select(kv => (kv.Value, ExportAnsiAndWideAttribute.IsWide(kv.Value, kv.Key.Item2))).Distinct().Count();

    /// <summary>Gets the number of implemented COM interface methods.</summary>
    public int ComMethodCount => this.methods.Where(kv => kv.Key.Item2.Contains("::")).Select(kv => kv.Value).Distinct().Count();

    /// <summary>Folds the many names of the C runtime and the Windows API sets together.</summary>
    /// <param name="dll">Name of the DLL.</param>
    /// <returns>The normalized name in lower case, with extension.</returns>
    public static string NormalizeDll(string dll)
    {
        string d = dll.ToLowerInvariant();
        if (!d.EndsWith(".dll") && !d.EndsWith(".drv") && !d.EndsWith(".exe"))
        {
            d += ".dll";
        }

        if (d.StartsWith("api-ms-win-crt-") || d == "ucrtbase.dll" || d == "ucrtbased.dll" || d.StartsWith("msvcr")
            || d.StartsWith("vcruntime") || d == "crtdll.dll")
        {
            return "msvcrt.dll";
        }

        if (d.StartsWith("api-ms-win-core-") || d.StartsWith("ext-ms-win-") || d == "kernelbase.dll")
        {
            return "kernel32.dll";
        }

        return d;
    }

    /// <summary>Finds the export name behind an ordinal of a built-in DLL (for display).</summary>
    /// <param name="dll">Name of the DLL.</param>
    /// <param name="ordinal">The export ordinal.</param>
    /// <returns>The export name, or null if it is unknown.</returns>
    public string? NameForOrdinal(string dll, ushort ordinal) =>
        this.methods.TryGetValue((NormalizeDll(dll), "#" + ordinal), out var m) ? m.Name : null;

    /// <summary>Checks whether the DLL is implemented in .NET; alternative names such as ucrtbase.dll are recognized.</summary>
    /// <param name="dll">Name of the DLL.</param>
    /// <returns>True if the DLL is built in.</returns>
    public bool IsBuiltinDll(string dll) => this.BuiltinDlls.Contains(NormalizeDll(dll));

    /// <summary>Checks whether the function has a .NET implementation.</summary>
    /// <param name="dll">Name of the DLL.</param>
    /// <param name="name">Export name, or "#" and the ordinal.</param>
    /// <returns>True if the function is implemented.</returns>
    public bool IsImplemented(string dll, string name) => this.FindMethod(NormalizeDll(dll), name, out _, out _);

    /// <summary>Determines the address for dll!name and creates the thunk if necessary.</summary>
    /// <param name="dll">Name of the DLL.</param>
    /// <param name="name">Export name, or "#" and the ordinal.</param>
    /// <param name="allowStub">Create a thunk even for a missing function; calling it ends the program.</param>
    /// <returns>Guest address of the thunk or variable; 0 = unknown (only if <paramref name="allowStub"/> is false).</returns>
    public uint Resolve(string dll, string name, bool allowStub)
    {
        string nd = NormalizeDll(dll);
        if (this.resolved.TryGetValue((nd, name), out var e))
        {
            return e.Address;
        }

        if (!this.FindMethod(nd, name, out var m, out var actual))
        {
            if (!allowStub)
            {
                return 0;
            }

            e = this.NewThunk(dll, name);
            this.resolved[(nd, name)] = e;
            return e.Address;
        }

        if (m.GetCustomAttribute<DataExportAttribute>() != null)
        {
            var call = new ApiCall(this.emu, 0, 0, name);
            uint addr = Convert.ToUInt32(m.Invoke(null, [call]));
            e = new ApiEntry { Dll = dll, Name = name, Address = addr, IsData = true };
            this.resolved[(nd, name)] = e;
            return addr;
        }

        e = this.NewThunk(dll, name);
        e.Method = m;
        e.Cdecl = this.cdecl[(actual, name)];
        e.Wide = ExportAnsiAndWideAttribute.IsWide(m, name);
        bool ansiAndWide = m.IsDefined(typeof(ExportAnsiAndWideAttribute));
        var ps = m.GetParameters();
        e.Params = new ParamKind[ps.Length];
        int bytes = 0;
        for (int i = 0; i < ps.Length; i++)
        {
            var t = ps[i].ParameterType;
            e.Params[i] = t switch
            {
                _ when t == typeof(ApiCall) => ParamKind.Call,
                _ when ansiAndWide && ps[i].Name == ExportAnsiAndWideAttribute.WideParameter => ParamKind.Wide,
                _ when t == typeof(uint) => ParamKind.U32,
                _ when t == typeof(int) => ParamKind.I32,
                _ when t == typeof(bool) => ParamKind.Bool,
                _ when t == typeof(double) => ParamKind.F64,
                _ when t == typeof(float) => ParamKind.F32,
                _ when t == typeof(long) => ParamKind.I64,
                _ when t == typeof(ulong) => ParamKind.U64,
                _ => throw new InvalidOperationException($"Parameter type {t} in {m.Name} not supported"),
            };
            bytes += e.Params[i] switch { ParamKind.Call or ParamKind.Wide => 0, ParamKind.F64 or ParamKind.I64 or ParamKind.U64 => 8, _ => 4 };
        }

        e.ArgBytes = bytes;
        this.resolved[(nd, name)] = e;
        return e.Address;
    }

    /// <summary>Finds the API function whose thunk contains the address.</summary>
    /// <param name="addr">Guest address in the thunk range.</param>
    /// <returns>The API function, or null if there is none.</returns>
    public ApiEntry? EntryAt(uint addr)
    {
        if (addr < ThunkBase)
        {
            return null;
        }

        uint id = (addr - ThunkBase) / ThunkStride;
        return id < this.thunks.Count ? this.thunks[(int)id] : null;
    }

    /// <summary>Runs the .NET implementation for the thunk at EIP and returns like "ret".</summary>
    /// <param name="eip">Address of the thunk.</param>
    public void Dispatch(uint eip)
    {
        // Deliver due asynchronous callbacks (timers, audio) before the call, like a thread switch
        if (this.emu.Async.Active)
        {
            this.emu.Async.Service();
        }

        var cpu = this.emu.Cpu;
        var e = this.EntryAt(eip);
        uint esp = cpu.R[X86Cpu.ESP];
        uint ret = this.emu.Mem.Read32(esp);
        if (e == null || (eip - ThunkBase) % ThunkStride != 0)
        {
            throw new GuestException(GuestException.AccessViolation, $"Jump to invalid address 0x{eip:X8} (caller 0x{ret:X8})", 8, eip);
        }

        if (e.Method == null)
        {
            throw new UnimplementedApiException(e.FullName, ret);
        }

        this.CallCount++;
        uint argBase = esp + 4;
        var call = new ApiCall(this.emu, argBase, ret, e.Name);
        var args = new object?[e.Params.Length];
        uint p = argBase;
        var mem = this.emu.Mem;
        for (int i = 0; i < args.Length; i++)
        {
            switch (e.Params[i])
            {
                case ParamKind.Call: args[i] = call; break;
                case ParamKind.Wide: args[i] = e.Wide; break;
                case ParamKind.U32: args[i] = mem.Read32(p); p += 4; break;
                case ParamKind.I32: args[i] = (int)mem.Read32(p); p += 4; break;
                case ParamKind.Bool: args[i] = mem.Read32(p) != 0; p += 4; break;
                case ParamKind.F32: args[i] = BitConverter.UInt32BitsToSingle(mem.Read32(p)); p += 4; break;
                case ParamKind.F64: args[i] = BitConverter.UInt64BitsToDouble(mem.Read64(p)); p += 8; break;
                case ParamKind.I64: args[i] = (long)mem.Read64(p); p += 8; break;
                case ParamKind.U64: args[i] = mem.Read64(p); p += 8; break;
            }
        }

        object? result;
        try
        {
            result = e.Method.Invoke(null, args);
        }
        catch (TargetInvocationException tie) when (tie.InnerException != null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }

        switch (result)
        {
            case null: break;
            case uint u: cpu.R[X86Cpu.EAX] = u; break;
            case int i: cpu.R[X86Cpu.EAX] = (uint)i; break;
            case bool b: cpu.R[X86Cpu.EAX] = b ? 1u : 0u; break;
            case long l: cpu.R[X86Cpu.EAX] = (uint)l; cpu.R[X86Cpu.EDX] = (uint)((ulong)l >> 32); break;
            case ulong ul: cpu.R[X86Cpu.EAX] = (uint)ul; cpu.R[X86Cpu.EDX] = (uint)(ul >> 32); break;
            case double d: cpu.FpuPush(d); break;
            case float f: cpu.FpuPush(f); break;
            default: throw new InvalidOperationException($"Return type {result.GetType()} not supported");
        }

        if (this.Trace)
        {
            this.TraceCall(e, args, result, ret);
        }

        if (call.ControlTransferred)
        {
            return;
        }

        cpu.R[X86Cpu.ESP] = argBase + (e.Cdecl ? 0u : (uint)e.ArgBytes);
        cpu.Eip = ret;
    }

    /// <summary>Registers a method under all its export names; methods without an export attribute are helpers.</summary>
    private void Register(string dll, bool cdeclDefault, MethodInfo m)
    {
        var exports = m.GetCustomAttributes<ExportAttribute>().ToArray();
        bool ansiAndWide = m.IsDefined(typeof(ExportAnsiAndWideAttribute));

        // COM methods are only reachable through vtables, under the name "Interface::Method"
        var names = m.GetCustomAttributes<ComMethodAttribute>().Select(c => c.ExportName).ToList();
        if (exports.Length == 0 && names.Count == 0 && !ansiAndWide)
        {
            return;
        }

        if (!m.IsPublic)
        {
            throw new InvalidOperationException($"Exported function {m.DeclaringType!.Name}.{m.Name} is not public");
        }

        if (names.Count == 0)
        {
            names.AddRange(exports.Select(e => e.Name ?? m.Name));
            if (ansiAndWide)
            {
                names.Add(m.Name + "A");
                names.Add(m.Name + "W");
            }
        }

        // Imports by ordinal arrive as "#<n>"; they are only valid for the DLL that defines them
        if (m.GetCustomAttribute<OrdinalAttribute>() is { } ordinal)
        {
            if (ansiAndWide)
            {
                throw new InvalidOperationException($"{dll}!{m.Name}: an ordinal cannot stand for the A and the W version");
            }

            names.Add("#" + ordinal.Ordinal);
        }

        bool cdecl = m.GetCustomAttribute<CdeclAttribute>() != null || (cdeclDefault && m.GetCustomAttribute<StdcallAttribute>() == null);
        foreach (var n in names)
        {
            if (!this.methods.TryAdd((dll, n), m))
            {
                throw new InvalidOperationException($"{dll}!{n} is exported more than once");
            }

            this.cdecl[(dll, n)] = cdecl;
            if (n.StartsWith('#'))
            {
                continue;
            }

            if (!this.byName.TryGetValue(n, out var l))
            {
                this.byName[n] = l = [];
            }

            if (!l.Contains(dll))
            {
                l.Add(dll);
            }
        }
    }

    private bool FindMethod(string dll, string name, out MethodInfo m, out string actualDll)
    {
        actualDll = dll;
        if (this.methods.TryGetValue((dll, name), out m!))
        {
            return true;
        }

        // Common forwardings (kernel32 -> ntdll etc.) and functions of the same name in other DLLs
        if (!name.StartsWith('#') && this.byName.TryGetValue(name, out var dlls))
        {
            actualDll = dlls[0];
            m = this.methods[(actualDll, name)];
            return true;
        }

        return false;
    }

    private ApiEntry NewThunk(string dll, string name)
    {
        var e = new ApiEntry { Dll = dll, Name = name, Address = ThunkBase + ((uint)this.thunks.Count * ThunkStride) };
        this.thunks.Add(e);
        return e;
    }

    private void TraceCall(ApiEntry e, object?[] args, object? result, uint ret)
    {
        var parts = args.Where((_, i) => e.Params[i] is not (ParamKind.Call or ParamKind.Wide)).Select(a => a switch
        {
            uint u => "0x" + u.ToString("X"),
            int i => i.ToString(),
            double d => d.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => a?.ToString() ?? "null",
        });
        string r = result switch { null => string.Empty, uint u => " = 0x" + u.ToString("X"), bool b => " = " + (b ? "TRUE" : "FALSE"), _ => " = " + result };
        this.emu.Log($"[api] {e.FullName}({string.Join(", ", parts)}){r}   <- 0x{ret:X8}");
    }
}
