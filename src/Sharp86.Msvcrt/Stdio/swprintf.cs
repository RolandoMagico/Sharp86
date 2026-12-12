using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// msvcrt: swprintf without length parameter (old Microsoft signature)
[Dll("msvcrt.dll", Cdecl = true)]
public static class swprintf
{
    public static int Call(ApiCall c, uint buf, uint fmt) => SWPrintf(buf, uint.MaxValue, Fmt(fmt, c.Args(2), true), false);
}
