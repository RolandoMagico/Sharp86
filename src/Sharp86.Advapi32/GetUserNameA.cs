using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

[Dll("advapi32.dll")]
public static class GetUserNameA
{
    public static bool Call(uint buf, uint pSize) => Kernel32.Kernel32Shared.NameOut(Environment.UserName, buf, pSize, false, true);
}
