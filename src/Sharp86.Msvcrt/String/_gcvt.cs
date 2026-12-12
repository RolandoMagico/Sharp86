using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _gcvt
{
    public static uint Call(double v, int digits, uint buf)
    {
        E.WriteAnsiString(buf, CFormat.FormatDouble(Math.Abs(v), 'g', digits, false).Insert(0, v < 0 ? "-" : ""));
        return buf;
    }
}
