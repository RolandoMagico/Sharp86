using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class swscanf
{
    public static int Call(ApiCall c, uint s, uint fmt) => CFormat.Scanf(M, StringInput(s, true), FmtStr(fmt, true), c.Args(2), true);
}
