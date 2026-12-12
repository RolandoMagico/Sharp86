using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlNtStatusToDosError
{
    public static uint Call(uint status) => status switch
    {
        0 => 0,
        0xC0000034 => 2,
        0xC0000022 => 5,
        0xC0000017 => 8,
        _ => 317
    };
}
