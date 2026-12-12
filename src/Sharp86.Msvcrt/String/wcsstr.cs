using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcsstr
{
    public static uint Call(uint h, uint n)
    {
        int i = U(h).IndexOf(U(n), StringComparison.Ordinal);
        return i < 0 ? 0 : h + (uint)i * 2;
    }
}
