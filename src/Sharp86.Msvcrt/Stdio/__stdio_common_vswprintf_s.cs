using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __stdio_common_vswprintf_s
{
    public static int Call(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va) => SWPrintf(buf, n, Fmt(fmt, new VaList(M, va), true), true);
}
