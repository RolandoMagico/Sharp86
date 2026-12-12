using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _printf_l
{
    public static int Call(ApiCall c, uint fmt, uint loc) => WriteString(StdoutFile, Fmt(fmt, c.Args(2), false), false);
}
