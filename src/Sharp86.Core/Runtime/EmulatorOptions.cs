namespace Sharp86.Runtime;

/// <summary>Settings for running a program.</summary>
public sealed class EmulatorOptions
{
    /// <summary>Path of the EXE on the host.</summary>
    public required string ExePath;

    /// <summary>Command-line arguments of the program (without the program name).</summary>
    public string[] Args = [];

    /// <summary>Log every API call.</summary>
    public bool Trace;

    /// <summary>Assemblies containing the DLL classes (Kernel32, Msvcrt, …).</summary>
    public IReadOnlyList<System.Reflection.Assembly> ApiAssemblies = [];

    /// <summary>Run without showing windows.</summary>
    public bool NoGui;

    /// <summary>Windows version reported to the program (GetVersion, GetVersionEx, PEB).</summary>
    public (int Major, int Minor, int Build) WindowsVersion = (10, 0, 19045);

    /// <summary>Language and region reported to the program (GetSystemDefaultLCID, GetLocaleInfo, …).</summary>
    public LocaleData Locale = Locales.EnUs;

    /// <summary>Compile hot x86 code to native code (dynamic recompiler); false = interpreter only.</summary>
    public bool Jit = true;

    /// <summary>Backend for audio (and later display/input). Default: <see cref="Sharp86.Host.HeadlessHost"/>.</summary>
    public Sharp86.Host.IHost? Host;

    /// <summary>Host directory for drive C:\; null = ~/.sharp86/drive_c.</summary>
    public string? CDrive;

    /// <summary>Saves the main window as a BMP file when the program first waits for input (--screenshot).</summary>
    public string? ScreenshotPath;

    /// <summary>Closes the main window (WM_CLOSE) this many milliseconds after it was created; 0 = never (--close-after).</summary>
    public uint CloseAfterMs;

    /// <summary>Receives log and error messages.</summary>
    public TextWriter Log = Console.Error;
}
