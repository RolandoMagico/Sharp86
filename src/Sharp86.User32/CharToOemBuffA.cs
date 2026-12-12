using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class CharToOemBuffA
{
    public static bool Call(uint src, uint dst, uint n)
    {
        M.Write(dst, ConsoleIO.Enc(437).GetBytes(Emulator.Ansi.GetString(M.ReadBytes(src, (int)n))));
        return true;
    }
}
