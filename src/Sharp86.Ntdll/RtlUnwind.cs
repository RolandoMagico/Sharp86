using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ntdll.NtdllShared;

namespace Sharp86.Ntdll;

[Dll("ntdll.dll")]
public static class RtlUnwind
{
    public static void Call(ApiCall c, uint frame, uint ip, uint rec, uint ret) => Kernel32.RtlUnwind.Call(c, frame, ip, rec, ret);
}
