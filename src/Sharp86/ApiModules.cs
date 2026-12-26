using Sharp86.Dlls;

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
        typeof(Lz32).Assembly,
        typeof(Dplayx).Assembly,
        typeof(Imm32).Assembly,
        typeof(Msvfw32).Assembly,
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
