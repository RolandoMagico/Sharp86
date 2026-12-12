using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Returns the comctl32 version (5.82, like the classic DLL without a manifest).</summary>
[Dll("comctl32.dll")]
public static class DllGetVersion
{
    public static uint Call(uint info)
    {
        // DLLVERSIONINFO: cbSize, dwMajorVersion, dwMinorVersion, dwBuildNumber, dwPlatformID
        M.Write32(info + 4, 5);
        M.Write32(info + 8, 82);
        M.Write32(info + 12, 19041);
        M.Write32(info + 16, 2);
        return 0;
    }
}
