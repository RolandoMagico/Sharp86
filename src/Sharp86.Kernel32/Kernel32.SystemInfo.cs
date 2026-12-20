using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: version, computer, directories, processors and memory of the system.</content>
public static partial class Kernel32
{
    public static bool FillVersion(uint p, bool wide)
    {
        uint size = M.Read32(p);
        var ver = E.Options.WindowsVersion;
        M.Write32(p + 4, (uint)ver.Major);
        M.Write32(p + 8, (uint)ver.Minor);
        M.Write32(p + 12, (uint)ver.Build);
        M.Write32(p + 16, 2);
        uint csd = p + 20;
        if (wide)
        {
            M.Fill(csd, 0, 256);
        }
        else
        {
            M.Fill(csd, 0, 128);
        }

        uint ext = csd + (wide ? 256u : 128u);
        if (size >= (wide ? 284u : 156u))
        {
            M.Fill(ext, 0, 8);
            M.Write8(ext + 6, 1);
        }

        return true;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint GetActiveProcessorCount(uint group) => 1;

    /// <summary>GetComputerNameA, GetComputerNameW: returns the name of the computer.</summary>
    [ExportAnsiAndWide]
    public static bool GetComputerName(uint buf, uint pSize, bool wide) => NameOut(Environment.MachineName.ToUpperInvariant(), buf, pSize, wide);

    /// <summary>GetComputerNameExA, GetComputerNameExW: returns the name of the computer.</summary>
    [ExportAnsiAndWide]
    public static bool GetComputerNameEx(uint type, uint buf, uint pSize, bool wide) => NameOut(Environment.MachineName.ToUpperInvariant(), buf, pSize, wide);

    [Export]
    public static uint GetCurrentProcessorNumber() => 0;

    [Export]
    public static bool GetLogicalProcessorInformation(uint buf, uint pLen)
    {
        M.Write32(pLen, 0);
        return FailB(ERROR_INSUFFICIENT_BUFFER);
    }

    [Export]
    public static uint GetMaximumProcessorCount(uint group) => 1;

    [Export]
    public static void GetNativeSystemInfo(uint p) => GetSystemInfo(p);

    [Export]
    public static bool GetNumaHighestNodeNumber(uint p)
    {
        M.Write32(p, 0);
        return true;
    }

    /// <summary>GetSystemDirectoryA, GetSystemDirectoryW: returns the system directory.</summary>
    [ExportAnsiAndWide]
    public static uint GetSystemDirectory(uint buf, uint size, bool wide) => Out(@"C:\windows\system32", buf, size, wide);

    [Export]
    public static void GetSystemInfo(uint p)
    {
        M.Fill(p, 0, 36);
        M.Write16(p, 0);
        M.Write32(p + 4, 0x1000);
        M.Write32(p + 8, 0x10000);
        M.Write32(p + 12, 0x7FFEFFFF);
        M.Write32(p + 16, 1);
        M.Write32(p + 20, 1);
        M.Write32(p + 24, 586);
        M.Write32(p + 28, 0x10000);
        M.Write16(p + 32, 6);
        M.Write16(p + 34, 0x0F06);
    }

    /// <summary>GetSystemWindowsDirectoryA, GetSystemWindowsDirectoryW: returns the Windows directory.</summary>
    [ExportAnsiAndWide]
    public static uint GetSystemWindowsDirectory(uint buf, uint size, bool wide) => Out(@"C:\windows", buf, size, wide);

    [Export]
    public static uint GetSystemWow64DirectoryA(uint buf, uint size) => OutA(@"C:\windows\syswow64", buf, size);

    [Export]
    public static uint GetVersion() => ((uint)E.Options.WindowsVersion.Build << 16) | ((uint)E.Options.WindowsVersion.Minor << 8) | (uint)E.Options.WindowsVersion.Major;

    /// <summary>GetVersionExA, GetVersionExW: returns the Windows version.</summary>
    [ExportAnsiAndWide]
    public static bool GetVersionEx(uint p, bool wide) => FillVersion(p, wide);

    /// <summary>GetWindowsDirectoryA, GetWindowsDirectoryW: returns the Windows directory.</summary>
    [ExportAnsiAndWide]
    public static uint GetWindowsDirectory(uint buf, uint size, bool wide) => Out(@"C:\windows", buf, size, wide);

    [Export]
    public static void GlobalMemoryStatus(uint p)
    {
        M.Write32(p, 32);
        M.Write32(p + 4, 30);
        M.Write32(p + 8, 0x7FFFFFFF);
        M.Write32(p + 12, 0x40000000);
        M.Write32(p + 16, 0x7FFFFFFF);
        M.Write32(p + 20, 0x40000000);
        M.Write32(p + 24, 0x7FFE0000);
        M.Write32(p + 28, 0x40000000);
    }

    [Export]
    public static bool GlobalMemoryStatusEx(uint p)
    {
        M.Write32(p + 4, 30);
        M.Write64(p + 8, 2UL << 30);
        M.Write64(p + 16, 1UL << 30);
        M.Write64(p + 24, 4UL << 30);
        M.Write64(p + 32, 3UL << 30);
        M.Write64(p + 40, 2UL << 30);
        M.Write64(p + 48, 1UL << 30);
        M.Write64(p + 56, 0);
        return true;
    }

    [Export]
    public static bool IsNativeVhdBoot(uint p)
    {
        M.Write32(p, 0);
        return true;
    }

    [Export]
    public static bool IsProcessorFeaturePresent(uint feature) => feature is 2 or 6 or 7 or 8 or 10 or 12 or 17 or 23;

    /// <summary>VerifyVersionInfoA, VerifyVersionInfoW: compares the Windows version with a condition.</summary>
    [ExportAnsiAndWide]
    public static bool VerifyVersionInfo(uint p, uint mask, ulong cond) => true;

    [Export]
    public static ulong VerSetConditionMask(ulong mask, uint type, byte cond) => mask | 1;
}
