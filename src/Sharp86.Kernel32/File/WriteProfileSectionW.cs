using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Replaces all keys of a section of win.ini.</summary>
[Dll("kernel32.dll")]
public static class WriteProfileSectionW
{
    public static bool Call(uint app, uint data) => WritePrivateProfileSectionW.Call(app, data, 0);
}
