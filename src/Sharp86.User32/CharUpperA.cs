using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class CharUpperA
{
    public static uint Call(uint p)
    {
        if (p < 0x10000)
            return (uint)char.ToUpperInvariant((char)p);
        E.WriteAnsiString(p, A(p).ToUpperInvariant());
        return p;
    }
}
