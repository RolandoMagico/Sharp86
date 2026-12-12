using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Reads a number from win.ini.</summary>
[Dll("kernel32.dll")]
public static class GetProfileIntA
{
    public static uint Call(uint app, uint key, int def) => GetPrivateProfileIntA.Call(app, key, def, 0);
}
