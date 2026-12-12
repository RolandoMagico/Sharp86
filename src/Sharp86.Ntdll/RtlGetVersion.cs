using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlGetVersion
{
    public static uint Call(uint p)
    {
        uint size = M.Read32(p);
        M.Write32(p + 4, 10);
        M.Write32(p + 8, 0);
        M.Write32(p + 12, 19045);
        M.Write32(p + 16, 2);
        M.Fill(p + 20, 0, 256);
        if (size >= 284)
        {
            M.Fill(p + 276, 0, 8);
            M.Write8(p + 282, 1);
        }

        return 0;
    }
}
