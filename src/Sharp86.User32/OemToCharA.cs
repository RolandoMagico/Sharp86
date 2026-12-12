using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class OemToCharA
{
    public static bool Call(uint src, uint dst)
    {
        E.WriteAnsiString(dst, ConsoleIO.Enc(437).GetString(M.ReadBytes(src, M.StrLen(src))));
        return true;
    }
}
