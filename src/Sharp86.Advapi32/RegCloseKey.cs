using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class RegCloseKey
{
    public static uint Call(uint h)
    {
        if (h < 0x80000000)
            E.Handles.Close(h);
        return 0;
    }
}
