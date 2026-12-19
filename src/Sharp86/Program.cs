using Sharp86.Dlls;
using Sharp86.Loader;
using Sharp86.Runtime;

namespace Sharp86;

/// <summary>All projects with simulated Windows DLLs (one class per DLL).</summary>
internal static class ApiModules
{
    /// <summary>The assemblies in which the emulator looks for DLL classes.</summary>
    public static readonly System.Reflection.Assembly[] All =
    [
        typeof(Kernel32).Assembly,
        typeof(Msvcrt).Assembly,
        typeof(User32).Assembly,
        typeof(Advapi32).Assembly,
        typeof(Ntdll).Assembly,
        typeof(Shell32).Assembly,
        typeof(Shlwapi).Assembly,
        typeof(Ws2_32).Assembly,
        typeof(Wsock32).Assembly,
        typeof(Winmm).Assembly,
        typeof(Dsound).Assembly,
        typeof(Dlls.Version).Assembly,
        typeof(Comctl32).Assembly,
        typeof(Comdlg32).Assembly,
        typeof(Winspool).Assembly,
        typeof(Ole32).Assembly,
        typeof(Oleaut32).Assembly,
        typeof(Oledlg).Assembly,
        typeof(Wininet).Assembly,
        typeof(Oleacc).Assembly,
        typeof(Ddraw).Assembly,
        typeof(Opengl32).Assembly,
        typeof(Gdi32).Assembly,
    ];
}

/// <summary>The command-line program.</summary>
public static class Program
{
    private const string Usage = """
        Sharp86 – runs 32-bit Windows programs (x86 PE) on macOS/Linux.

        Usage:  Sharp86 [options] program.exe [arguments ...]

        Options:
          --trace          log every Windows API call (stderr)
          --imports        list the EXE's imports and show which ones are implemented
          --no-gui         headless: no window (windows are drawn off-screen), MessageBox on the console
          --no-sound       do not play sounds (PlaySound)
          --c-drive <dir>  directory for drive C:\ (default: ~/.sharp86/drive_c)
          --stats          print instruction and API statistics at the end
          --no-jit         interpret all x86 code (no dynamic recompiler)
          --lang <name>    language/region reported to the program, e.g. de-DE, en-GB, fr (default: the Mac's setting)
          --winver <ver>   Windows version reported to the program: 10 (default), 8.1, 8, 7, vista, xp
          --windowed       stay in a window when the program wants fullscreen (Alt+Enter toggles)
          --screen <WxH>   size of the emulated desktop (default: size of the display, headless 1920x1080)
          --screenshot <file.bmp>  save the main window as a BMP when the program waits for input
          --close-after <ms>       close the main window (WM_CLOSE) after this many milliseconds
          --reg <file.reg>         import a .reg file into the registry before starting (can be repeated)

        Drives:  C:\ -> --c-drive,  Z:\ -> the Mac's root "/" (as in Wine)
        """;

    /// <summary>Runs the program given on the command line.</summary>
    /// <param name="args">The options, the EXE and the arguments of the program.</param>
    /// <returns>Exit code of the process.</returns>
    public static int Main(string[] args)
    {
        bool trace = false, imports = false, noGui = false, stats = false, noSound = false, noJit = false, windowed = false;
        string? cDrive = null, screenshot = null;
        uint closeAfter = 0;
        (int, int)? screen = null;
        (int, int, int) winver = (10, 0, 19045);
        Sharp86.Runtime.LocaleData? locale = null;
        var regFiles = new List<string>();
        int i = 0;
        for (; i < args.Length && args[i].StartsWith("--"); i++)
        {
            switch (args[i])
            {
                case "--trace": trace = true; break;
                case "--imports": imports = true; break;
                case "--no-gui": noGui = true; break;
                case "--no-sound": noSound = true; break;
                case "--stats": stats = true; break;
                case "--no-jit": noJit = true; break;
                case "--windowed": windowed = true; break;
                case "--lang" when i + 1 < args.Length:
                    locale = Sharp86.Runtime.Locales.ByName(args[++i]);
                    if (locale == null)
                    {
                        Console.Error.WriteLine($"sharp86: unsupported --lang {args[i]} (supported: " +
                            string.Join(", ", Sharp86.Runtime.Locales.All.Select(l => l.Name)) + ")");
                        return 2;
                    }

                    break;
                case "--winver" when i + 1 < args.Length:
                    {
                        (int, int, int)? v = args[++i].ToLowerInvariant() switch
                        {
                            "10" or "11" => (10, 0, 19045),
                            "8.1" => (6, 3, 9600),
                            "8" => (6, 2, 9200),
                            "7" => (6, 1, 7601),
                            "vista" => (6, 0, 6002),
                            "xp" => (5, 1, 2600),
                            _ => null,
                        };
                        if (v == null)
                        {
                            Console.Error.WriteLine($"sharp86: unknown --winver {args[i]} (10, 8.1, 8, 7, vista, xp)");
                            return 2;
                        }

                        winver = v.Value;
                        break;
                    }

                case "--screen" when i + 1 < args.Length:
                    {
                        var wh = args[++i].Split('x', 'X');
                        if (wh.Length != 2 || !int.TryParse(wh[0], out int scrW) || !int.TryParse(wh[1], out int scrH) || scrW < 320 || scrH < 200)
                        {
                            Console.Error.WriteLine($"sharp86: invalid --screen {args[i]} (expected e.g. 1280x720)");
                            return 2;
                        }

                        screen = (scrW, scrH);
                        break;
                    }

                case "--c-drive" when i + 1 < args.Length: cDrive = args[++i]; break;
                case "--reg" when i + 1 < args.Length: regFiles.Add(args[++i]); break;
                case "--screenshot" when i + 1 < args.Length: screenshot = Path.GetFullPath(args[++i]); break;
                case "--close-after" when i + 1 < args.Length && uint.TryParse(args[i + 1], out closeAfter): i++; break;
                case "--help": Console.WriteLine(Usage); return 0;
                default: Console.Error.WriteLine($"Unknown option {args[i]}\n\n{Usage}"); return 2;
            }
        }

        if (i >= args.Length)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        string exe = args[i];
        if (!File.Exists(exe))
        {
            Console.Error.WriteLine($"sharp86: file not found: {exe}");
            return 2;
        }

        // With a display, the window runs on the main thread (required by macOS) and the emulator on a worker thread;
        // the window opens only when the program shows one.
        Sharp86.Host.IHost host = noGui || imports ? new Sharp86.Host.HeadlessHost(sound: !noSound) : new Sharp86.Host.MonoGame.MonoGameHost(sound: !noSound, windowed: windowed);

        // the virtual monitor: --screen, else the size of the Mac's display, else 1920x1080
        if ((screen ?? host.Display.DesktopSize) is var (dw, dh))
        {
            User32.SetDesktopSize(dw, dh);
        }

        locale ??= Sharp86.Runtime.Locales.DetectHost();
        if (trace)
        {
            Console.Error.WriteLine($"sharp86: language {locale.Name}");
        }

        if (trace)
        {
            Console.Error.WriteLine($"sharp86: virtual monitor {User32.DesktopWidth}x{User32.DesktopHeight}");
        }

        var emu = new Emulator(new EmulatorOptions
        {
            ExePath = exe,
            Args = args[(i + 1)..],
            Trace = trace,
            NoGui = noGui,
            CDrive = cDrive,
            ScreenshotPath = screenshot,
            CloseAfterMs = closeAfter,
            Jit = !noJit,
            WindowsVersion = winver,
            Locale = locale,
            ApiAssemblies = ApiModules.All,
            Host = host,
        });

        if (imports)
        {
            return ListImports(emu, exe);
        }

        foreach (var reg in regFiles)
        {
            if (!File.Exists(reg))
            {
                Console.Error.WriteLine($"sharp86: file not found: {reg}");
                return 2;
            }

            int n = Advapi32.ImportFile(reg);
            Console.Error.WriteLine($"sharp86: imported {n} registry value(s) from {Path.GetFileName(reg)}");
        }

        try
        {
            emu.Load();
        }
        catch (Exception ex) when (ex is BadImageFormatException or DllNotFoundException or EntryPointNotFoundException or IOException)
        {
            Console.Error.WriteLine($"sharp86: {ex.Message}");
            return 2;
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        int code = host is Sharp86.Host.MonoGame.MonoGameHost mg ? mg.Run(emu.Run) : emu.Run();
        if (stats)
        {
            Console.Error.WriteLine($"sharp86: exit code {code}, {emu.Cpu.InstructionCount:N0} x86 instructions, {emu.Api.CallCount:N0} API calls, {sw.Elapsed.TotalSeconds:F2} s " +
                                    $"({emu.Cpu.InstructionCount / Math.Max(sw.Elapsed.TotalSeconds, 0.001) / 1e6:F1} MIPS)" +
                                    (emu.Cpu.Jit is { } jit
                                        ? $", {jit.BlocksCompiled:N0} blocks compiled in {jit.CompileTime.TotalSeconds:F2} s ({jit.BlocksDropped:N0} dropped), " +
                                          $"{100.0 * jit.CompiledInstructions / Math.Max(1, emu.Cpu.InstructionCount):F1} % of the instructions in compiled code, {jit.BlockRuns:N0} block runs"
                                        : string.Empty));
        }

        return code;
    }

    private static int ListImports(Emulator emu, string exe)
    {
        var img = new PeImage(File.ReadAllBytes(exe));
        img.Map(emu.Space, Path.GetFileName(exe));
        Console.WriteLine($"{Path.GetFileName(exe)}: ImageBase 0x{img.ImageBase:X8}, entry point 0x{img.ImageBase + img.EntryPointRva:X8}, Subsystem {(img.Subsystem == 2 ? "GUI" : img.Subsystem == 3 ? "console" : img.Subsystem.ToString())}");
        int missing = 0;
        foreach (var g in img.Imports.Concat(img.DelayImports).GroupBy(x => (x.Dll.ToUpperInvariant(), x.Delay)))
        {
            string dllName = g.First().Dll;
            bool builtin = emu.Api.IsBuiltinDll(dllName);
            Console.WriteLine($"\n{dllName}{(g.Key.Delay ? "  (delay-load)" : string.Empty)}{(builtin ? string.Empty : "  (not a built-in DLL – must be located next to the EXE)")}");
            foreach (var imp in g)
            {
                bool ok = builtin && emu.Api.IsImplemented(imp.Dll, imp.Name ?? "#" + imp.Ordinal);
                if (builtin && !ok)
                {
                    missing++;
                }

                string shown = imp.Name ?? $"#{imp.Ordinal}" + (emu.Api.NameForOrdinal(imp.Dll, imp.Ordinal) is string n ? $" ({n})" : string.Empty);
                Console.WriteLine($"  {(ok ? "✓" : builtin ? "✗" : "?")} {shown}");
            }
        }

        Console.WriteLine($"\n{img.Imports.Count + img.DelayImports.Count} imports ({img.DelayImports.Count} delay-load), {missing} of them missing in the emulator ({emu.Api.ImplementedCount} functions implemented).");
        return missing == 0 ? 0 : 1;
    }
}
