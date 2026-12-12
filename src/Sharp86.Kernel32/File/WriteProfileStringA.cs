using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Writes a value to win.ini.</summary>
[Dll("kernel32.dll")]
public static class WriteProfileStringA
{
    public static bool Call(uint app, uint key, uint value) => WritePrivateProfileStringA.Call(app, key, value, 0);
}
