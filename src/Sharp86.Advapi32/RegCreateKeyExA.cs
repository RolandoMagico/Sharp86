using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class RegCreateKeyExA
{
    public static uint Call(uint h, uint sub, uint res, uint cls, uint opt, uint sam, uint sa, uint phk, uint disp)
    {
        if (disp != 0)
            M.Write32(disp, 1);
        return Open(h, A(sub), phk, true);
    }
}
