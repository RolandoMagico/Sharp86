using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcstod
{
    public static double Call(uint s, uint pEnd)
    {
        var(v, n) = CFormat.ParseDoublePrefix(U(s));
        EndPtr(pEnd, s, n, 2);
        return v;
    }
}
