using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shell32.Shell32Shared;

namespace Sharp86.Shell32;

[Dll("shell32.dll")]
public static class ShellExecuteA
{
    public static uint Call(uint hwnd, uint op, uint file, uint parms, uint dir, int show)
    {
        E.Log($"sharp86: ShellExecute(\"{A(file)}\") is not supported.");
        return 2;
    }
}
