using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shell32.Shell32Shared;

namespace Sharp86.Shell32;

[Dll("shell32.dll")]
public static class SHGetFolderPathA
{
    public static uint Call(uint hwnd, uint csidl, uint token, uint flags, uint path)
    {
        string f = FolderFor(csidl);
        EnsureExists(f);
        E.WriteAnsiString(path, f);
        return 0;
    }
}
