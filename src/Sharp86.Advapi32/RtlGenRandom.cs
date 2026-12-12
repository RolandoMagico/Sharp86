using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
[Export("SystemFunction036")]
public static class RtlGenRandom
{
    public static bool Call(uint buf, uint len)
    {
        var b = new byte[len];
        RandomNumberGenerator.Fill(b);
        M.Write(buf, b);
        return true;
    }
}
