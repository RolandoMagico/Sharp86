using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Replaces the special locale IDs (LOCALE_USER_DEFAULT, …) by a real locale.</summary>
[Dll("kernel32.dll")]
public static class ConvertDefaultLocale
{
    public static uint Call(uint lcid)
    {
        if (lcid is 0 or 0x400 or 0x800) return GetUserDefaultLCID.Call();
        if ((lcid & 0xFC00) == 0) return lcid | 0x400; // SUBLANG_NEUTRAL -> SUBLANG_DEFAULT
        return lcid;
    }
}
