using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __stdio_common_vswprintf
{
    public static int Call(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va)
    {
        string s = Fmt(fmt, new VaList(M, va), true);
        if (buf == 0)
            return s.Length;
        int r = SWPrintf(buf, n, s, true);
        return (opts & 2) != 0 || s.Length < n ? r : -1;
    }
}
