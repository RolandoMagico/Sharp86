using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class NtQueryInformationProcess
{
    public static uint Call(uint h, uint cls, uint info, uint len, uint ret) => 0xC0000003;
}
