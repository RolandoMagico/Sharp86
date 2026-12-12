using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class RegDeleteValueW
{
    public static uint Call(uint h, uint name)
    {
        var p = KeyPath(h);
        return p != null && Store.TryGetValue(p, out var v) && v.Remove(U(name)) ? 0 : ERROR_FILE_NOT_FOUND;
    }
}
