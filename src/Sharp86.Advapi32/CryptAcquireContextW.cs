using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class CryptAcquireContextW
{
    public static bool Call(uint ph, uint c, uint p, uint t, uint f)
    {
        M.Write32(ph, 0x5000);
        return true;
    }
}
