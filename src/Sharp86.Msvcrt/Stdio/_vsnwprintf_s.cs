using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _vsnwprintf_s
{
    public static int Call(uint buf, uint size, uint n, uint fmt, uint va) => SWPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, new VaList(M, va), true), true);
}
