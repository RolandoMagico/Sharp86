using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlInitUnicodeString
{
    public static void Call(uint us, uint s)
    {
        int len = s == 0 ? 0 : M.WcsLen(s) * 2;
        M.Write16(us, (ushort)len);
        M.Write16(us + 2, (ushort)(s == 0 ? 0 : len + 2));
        M.Write32(us + 4, s);
    }
}
