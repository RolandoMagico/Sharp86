using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class GetTokenInformation
{
    public static bool Call(uint h, uint cls, uint info, uint len, uint ret) => FailB(ERROR_INVALID_HANDLE);
}
