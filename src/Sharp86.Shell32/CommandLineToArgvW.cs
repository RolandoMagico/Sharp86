using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shell32.Shell32Shared;

namespace Sharp86.Shell32;

[Dll("shell32.dll")]
public static class CommandLineToArgvW
{
    public static uint Call(uint cmd, uint pArgc)
    {
        var args = SplitCommandLine(U(cmd));
        uint arr = E.ProcessHeap.Alloc((uint)(args.Count + 1) * 4, true);
        for (int i = 0; i < args.Count; i++)
            M.Write32(arr + (uint)i * 4, E.AllocUtf16(args[i]));
        M.Write32(pArgc, (uint)args.Count);
        return arr;
    }
}
