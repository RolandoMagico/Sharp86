using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shell32.Shell32Shared;

namespace Sharp86.Shell32;

[Dll("shell32.dll")]
public static class SHGetSpecialFolderPathA
{
    public static bool Call(uint hwnd, uint path, uint csidl, bool create) => SHGetFolderPathA.Call(hwnd, csidl, 0, 0, path) == 0;
}
