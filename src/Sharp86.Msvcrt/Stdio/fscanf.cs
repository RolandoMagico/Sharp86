using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fscanf
{
    public static int Call(ApiCall c, uint f, uint fmt) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, false), c.Args(2), false);
}
