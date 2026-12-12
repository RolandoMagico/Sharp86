using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class IsCharAlphaNumericA
{
    public static bool Call(uint c) => char.IsLetterOrDigit(Emulator.Ansi.GetString([(byte)c])[0]);
}
