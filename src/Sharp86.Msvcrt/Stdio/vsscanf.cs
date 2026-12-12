using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class vsscanf
{
    public static int Call(uint s, uint fmt, uint va) => CFormat.Scanf(M, StringInput(s, false), FmtStr(fmt, false), new VaList(M, va), false);
}
