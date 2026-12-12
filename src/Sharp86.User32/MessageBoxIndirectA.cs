using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class MessageBoxIndirectA
{
    public static int Call(uint p) => Show(A(M.Read32(p + 12)), A(M.Read32(p + 16)), M.Read32(p + 20));
}
