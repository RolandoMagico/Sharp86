using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class printf
{
    public static int Call(ApiCall c, uint fmt) => WriteString(StdoutFile, Fmt(fmt, c.Args(1), false), false);
}
