using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class sprintf_s
{
    public static int Call(ApiCall c, uint buf, uint size, uint fmt) => SPrintf(buf, size, Fmt(fmt, c.Args(3), false), true);
}
