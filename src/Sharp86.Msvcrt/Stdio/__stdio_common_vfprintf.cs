using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// UCRT (Visual Studio 2015+): all printf variants go through these functions
[Dll("msvcrt.dll", Cdecl = true)]
public static class __stdio_common_vfprintf
{
    public static int Call(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), false), false);
}
