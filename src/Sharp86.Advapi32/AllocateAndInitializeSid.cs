using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class AllocateAndInitializeSid
{
    public static bool Call(uint auth, uint count, uint a, uint b, uint c, uint d, uint e, uint f, uint g, uint h, uint psid)
    {
        M.Write32(psid, E.ProcessHeap.Alloc(32, true));
        return true;
    }
}
