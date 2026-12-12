using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class CheckTokenMembership
{
    public static bool Call(uint token, uint sid, uint pIs)
    {
        M.Write32(pIs, 0);
        return true;
    }
}
