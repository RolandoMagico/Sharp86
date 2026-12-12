using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class wvsprintfA
{
    public static int Call(uint buf, uint fmt, uint va) => WsOut(buf, CFormat.Printf(M, M.ReadAnsi(fmt), new VaList(M, va), false), false);
}
