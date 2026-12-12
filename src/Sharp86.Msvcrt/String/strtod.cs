using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strtod
{
    public static double Call(uint s, uint pEnd)
    {
        var(v, n) = CFormat.ParseDoublePrefix(AnsiAt(s));
        EndPtr(pEnd, s, n, 1);
        return v;
    }
}
