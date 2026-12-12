using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class vprintf
{
    public static int Call(uint fmt, uint va) => WriteString(StdoutFile, Fmt(fmt, new VaList(M, va), false), false);
}
