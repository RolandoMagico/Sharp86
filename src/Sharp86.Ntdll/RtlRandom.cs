using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlRandom
{
    public static uint Call(uint seed)
    {
        uint s = M.Read32(seed) * 1103515245 + 12345;
        M.Write32(seed, s);
        return s & 0x7FFFFFFF;
    }
}
