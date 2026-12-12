using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlInitAnsiString
{
    public static void Call(uint a, uint s)
    {
        int len = s == 0 ? 0 : M.StrLen(s);
        M.Write16(a, (ushort)len);
        M.Write16(a + 2, (ushort)(s == 0 ? 0 : len + 1));
        M.Write32(a + 4, s);
    }
}
