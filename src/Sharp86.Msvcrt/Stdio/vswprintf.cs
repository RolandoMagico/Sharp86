using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class vswprintf
{
    public static int Call(uint buf, uint fmt, uint va) => SWPrintf(buf, uint.MaxValue, Fmt(fmt, new VaList(M, va), true), false);
}
