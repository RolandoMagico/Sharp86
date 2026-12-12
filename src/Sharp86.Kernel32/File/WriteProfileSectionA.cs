using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Replaces all keys of a section of win.ini.</summary>
[Dll("kernel32.dll")]
public static class WriteProfileSectionA
{
    public static bool Call(uint app, uint data) => WritePrivateProfileSectionA.Call(app, data, 0);
}
