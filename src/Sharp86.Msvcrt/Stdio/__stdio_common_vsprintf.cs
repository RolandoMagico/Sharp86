using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __stdio_common_vsprintf
{
    public static int Call(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va)
    {
        string s = Fmt(fmt, new VaList(M, va), false);
        bool standard = (opts & 2) != 0; // _CRT_INTERNAL_PRINTF_STANDARD_SNPRINTF_BEHAVIOR
        if (buf == 0)
            return Latin1.GetByteCount(s);
        int r = SPrintf(buf, n, s, true);
        return standard || s.Length < n ? r : -1;
    }
}
