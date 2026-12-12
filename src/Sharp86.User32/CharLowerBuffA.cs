using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class CharLowerBuffA
{
    public static uint Call(uint p, uint n)
    {
        var s = Emulator.Ansi.GetString(M.ReadBytes(p, (int)n)).ToLowerInvariant();
        M.Write(p, Emulator.Ansi.GetBytes(s));
        return n;
    }
}
