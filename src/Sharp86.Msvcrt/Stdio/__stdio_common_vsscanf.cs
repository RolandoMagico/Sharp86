using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __stdio_common_vsscanf
{
    public static int Call(ulong opts, uint s, uint n, uint fmt, uint loc, uint va) => CFormat.Scanf(M, StringInput(s, false, n == 0xFFFFFFFF ? int.MaxValue : (int)n), FmtStr(fmt, false), new VaList(M, va), false);
}
