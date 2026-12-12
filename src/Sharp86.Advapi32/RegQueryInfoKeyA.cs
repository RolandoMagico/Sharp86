using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class RegQueryInfoKeyA
{
    public static uint Call(uint h, uint c, uint pc, uint r, uint sk, uint msk, uint mc, uint v, uint mvn, uint mvd, uint sd, uint ft)
    {
        foreach (var p in new[]
        {
            sk,
            msk,
            mc,
            v,
            mvn,
            mvd,
            sd
        }

        )
            if (p != 0)
                M.Write32(p, 0);
        return 0;
    }
}
