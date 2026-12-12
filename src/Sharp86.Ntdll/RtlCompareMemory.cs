using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlCompareMemory
{
    public static uint Call(uint a, uint b, uint n)
    {
        uint i = 0;
        while (i < n && M.Read8(a + i) == M.Read8(b + i))
            i++;
        return i;
    }
}
