using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class RegQueryValueExA
{
    public static uint Call(uint h, uint name, uint res, uint pType, uint data, uint pSize) => Query(h, A(name), pType, data, pSize, false);
}
