using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
[Cdecl]
public static class wsprintfA
{
    public static int Call(ApiCall c, uint buf, uint fmt) => WsOut(buf, CFormat.Printf(M, M.ReadAnsi(fmt), c.Args(2), false), false);
}
